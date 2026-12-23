package deploy

import (
	"context"
	"errors"
	"fmt"

	appsv1 "k8s.io/api/apps/v1"
	corev1 "k8s.io/api/core/v1"
	apierrors "k8s.io/apimachinery/pkg/api/errors"
	"k8s.io/apimachinery/pkg/api/resource"
	metav1 "k8s.io/apimachinery/pkg/apis/meta/v1"
	"k8s.io/apimachinery/pkg/util/intstr"
	"k8s.io/client-go/kubernetes"
	"k8s.io/client-go/rest"
	"k8s.io/client-go/tools/clientcmd"
)

// K8sDeploymentSpec defines Kubernetes-specific deployment parameters.
type K8sDeploymentSpec struct {
	Namespace      string
	Replicas       int32
	MemoryRequest  string
	CPURequest     string
	MemoryLimit    string
	CPULimit       string
	ImageURI       string
	ServiceAccount string
	EnvVars        map[string]string
	SecretRefs     map[string]string // env var name -> Kubernetes secret name
}

// GKEDeployer handles deployment to Google Kubernetes Engine.
type GKEDeployer struct {
	config    *GCPConfig
	clientset kubernetes.Interface
}

// NewGKEDeployer creates a deployer for GKE using in-cluster or external config.
func NewGKEDeployer(cfg *GCPConfig) (*GKEDeployer, error) {
	config, err := rest.InClusterConfig()
	if errors.Is(err, rest.ErrNotInCluster) {
		// Outside a cluster, use the same kubeconfig as kubectl
		config, err = clientcmd.NewNonInteractiveDeferredLoadingClientConfig(
			clientcmd.NewDefaultClientConfigLoadingRules(), nil).ClientConfig()
	}
	if err != nil {
		return nil, fmt.Errorf("creating k8s config: %w", err)
	}

	clientset, err := kubernetes.NewForConfig(config)
	if err != nil {
		return nil, fmt.Errorf("creating k8s client: %w", err)
	}

	return &GKEDeployer{
		config:    cfg,
		clientset: clientset,
	}, nil
}

func (g *GKEDeployer) buildContainerEnv(spec K8sDeploymentSpec) ([]corev1.EnvVar, error) {
	var envs []corev1.EnvVar

	for k, v := range spec.EnvVars {
		envs = append(envs, corev1.EnvVar{Name: k, Value: v})
	}

	for envName, secretName := range spec.SecretRefs {
		envs = append(envs, corev1.EnvVar{
			Name: envName,
			ValueFrom: &corev1.EnvVarSource{
				SecretKeyRef: &corev1.SecretKeySelector{
					LocalObjectReference: corev1.LocalObjectReference{
						Name: secretName,
					},
					Key: "value",
				},
			},
		})
	}

	return envs, nil
}

// Deploy creates or updates a Deployment and Service in GKE.
func (g *GKEDeployer) Deploy(ctx context.Context, spec K8sDeploymentSpec) error {
	envVars, err := g.buildContainerEnv(spec)
	if err != nil {
		return fmt.Errorf("building env vars: %w", err)
	}

	deployment := &appsv1.Deployment{
		ObjectMeta: metav1.ObjectMeta{
			Name:      g.config.ServiceName,
			Namespace: spec.Namespace,
		},
		Spec: appsv1.DeploymentSpec{
			Replicas: &spec.Replicas,
			Selector: &metav1.LabelSelector{
				MatchLabels: map[string]string{"app": g.config.ServiceName},
			},
			Template: corev1.PodTemplateSpec{
				ObjectMeta: metav1.ObjectMeta{
					Labels: map[string]string{"app": g.config.ServiceName},
				},
				Spec: corev1.PodSpec{
					ServiceAccountName: spec.ServiceAccount,
					Containers: []corev1.Container{
						{
							Name:  "agent",
							Image: spec.ImageURI,
							Env:   envVars,
							Resources: corev1.ResourceRequirements{
								Requests: corev1.ResourceList{
									corev1.ResourceMemory: resource.MustParse(spec.MemoryRequest),
									corev1.ResourceCPU:    resource.MustParse(spec.CPURequest),
								},
								Limits: corev1.ResourceList{
									corev1.ResourceMemory: resource.MustParse(spec.MemoryLimit),
									corev1.ResourceCPU:    resource.MustParse(spec.CPULimit),
								},
							},
							ReadinessProbe: &corev1.Probe{
								HTTPGet: &corev1.HTTPGetAction{
									Path: "/health/ready",
									Port: intstr.FromInt(8080),
								},
								TimeoutSeconds: 5,
							},
						},
					},
				},
			},
		},
	}

	deployments := g.clientset.AppsV1().Deployments(spec.Namespace)
	_, err = deployments.Create(ctx, deployment, metav1.CreateOptions{})
	if apierrors.IsAlreadyExists(err) {
		_, err = deployments.Update(ctx, deployment, metav1.UpdateOptions{})
	}
	if err != nil {
		return fmt.Errorf("creating deployment: %w", err)
	}

	service := &corev1.Service{
		ObjectMeta: metav1.ObjectMeta{
			Name:      g.config.ServiceName,
			Namespace: spec.Namespace,
		},
		Spec: corev1.ServiceSpec{
			Selector: map[string]string{"app": g.config.ServiceName},
			Ports: []corev1.ServicePort{
				{
					Port:       80,
					TargetPort: intstr.FromInt(8080),
				},
			},
		},
	}

	_, err = g.clientset.CoreV1().Services(spec.Namespace).Create(ctx, service, metav1.CreateOptions{})
	// An existing Service already points at the same pods
	if err != nil && !apierrors.IsAlreadyExists(err) {
		return fmt.Errorf("creating service: %w", err)
	}

	return nil
}
