package deploy

import (
	"archive/tar"
	"compress/gzip"
	"context"
	"fmt"
	"io"
	"io/fs"
	"os"
	"path"
	"strings"
	"time"

	cloudbuild "cloud.google.com/go/cloudbuild/apiv1/v2"
	"cloud.google.com/go/cloudbuild/apiv1/v2/cloudbuildpb"
	"cloud.google.com/go/storage"
	"google.golang.org/protobuf/types/known/durationpb"
)

// ContainerSpec defines the container image build parameters.
type ContainerSpec struct {
	ImageName    string
	Dockerfile   string // path inside BuildContext
	BuildContext string // local folder to upload
	SourceBucket string // Cloud Storage bucket that receives the upload
	Tags         []string
}

// ImageBuilder abstracts container image construction.
type ImageBuilder interface {
	Build(ctx context.Context, spec ContainerSpec) (string, error)
}

// CloudBuildClient implements ImageBuilder using Google Cloud Build.
type CloudBuildClient struct {
	projectID string
	region    string // of the Artifact Registry repository
	timeout   time.Duration
}

// NewCloudBuildClient creates a Cloud Build client with specified timeout.
func NewCloudBuildClient(projectID, region string, timeout time.Duration) *CloudBuildClient {
	if timeout == 0 {
		timeout = 10 * time.Minute
	}
	return &CloudBuildClient{
		projectID: projectID,
		region:    region,
		timeout:   timeout,
	}
}

// Build submits a build to Cloud Build and returns the resulting image URI.
func (c *CloudBuildClient) Build(ctx context.Context, spec ContainerSpec) (string, error) {
	client, err := cloudbuild.NewClient(ctx)
	if err != nil {
		return "", fmt.Errorf("creating cloud build client: %w", err)
	}
	defer client.Close()

	// Construct Artifact Registry URI (gcr.io is deprecated)
	imageURI := fmt.Sprintf("%s-docker.pkg.dev/%s/incidentops/%s",
		c.region, c.projectID, spec.ImageName)

	if len(spec.Tags) > 0 {
		imageURI = fmt.Sprintf("%s:%s", imageURI, spec.Tags[0])
	}

	object, err := uploadSource(ctx, spec.SourceBucket, spec.BuildContext)
	if err != nil {
		return "", fmt.Errorf("uploading source: %w", err)
	}

	build := &cloudbuildpb.Build{
		Source: &cloudbuildpb.Source{
			Source: &cloudbuildpb.Source_StorageSource{
				StorageSource: &cloudbuildpb.StorageSource{Bucket: spec.SourceBucket, Object: object},
			},
		},
		Steps: []*cloudbuildpb.BuildStep{
			{
				Name: "gcr.io/cloud-builders/docker",
				Args: []string{"build", "-t", imageURI, "-f", spec.Dockerfile, "."},
			},
		},
		Images: []string{imageURI},
		// The build has an identity of its own, which may only build and push
		ServiceAccount: fmt.Sprintf("projects/%[1]s/serviceAccounts/incidentops-build@%[1]s.iam.gserviceaccount.com", c.projectID),
		Options: &cloudbuildpb.BuildOptions{
			MachineType: cloudbuildpb.BuildOptions_N1_HIGHCPU_8,
			Logging:     cloudbuildpb.BuildOptions_CLOUD_LOGGING_ONLY, // needed with ServiceAccount
		},
		Timeout: &durationpb.Duration{Seconds: int64(c.timeout.Seconds())},
	}

	req := &cloudbuildpb.CreateBuildRequest{
		ProjectId: c.projectID,
		Build:     build,
	}

	op, err := client.CreateBuild(ctx, req)
	if err != nil {
		return "", fmt.Errorf("submitting build: %w", err)
	}

	result, err := op.Wait(ctx)
	if err != nil {
		return "", fmt.Errorf("waiting for build completion: %w", err)
	}

	if result.Status != cloudbuildpb.Build_SUCCESS {
		return "", fmt.Errorf("build failed with status: %v", result.Status)
	}

	return imageURI, nil
}

// uploadSource packs dir as a .tgz file in the bucket and returns the object
// name. Files and folders that start with a dot (.git, .env) stay local. All
// others are uploaded, even those that .dockerignore lists.
func uploadSource(ctx context.Context, bucket, dir string) (string, error) {
	ctx, cancel := context.WithCancel(ctx)
	defer cancel() // an unfinished upload is dropped, not saved

	client, err := storage.NewClient(ctx)
	if err != nil {
		return "", err
	}
	defer client.Close()

	object := fmt.Sprintf("source/%d.tgz", time.Now().UnixNano())
	upload := client.Bucket(bucket).Object(object).NewWriter(ctx)
	zipped := gzip.NewWriter(upload)
	archive := tar.NewWriter(zipped)

	err = fs.WalkDir(os.DirFS(dir), ".", func(name string, entry fs.DirEntry, err error) error {
		if err != nil || name == "." {
			return err
		}
		if strings.HasPrefix(path.Base(name), ".") {
			if entry.IsDir() {
				return fs.SkipDir
			}
			return nil
		}
		if !entry.Type().IsRegular() {
			return nil
		}
		info, err := entry.Info()
		if err != nil {
			return err
		}
		if err := archive.WriteHeader(&tar.Header{Name: name, Mode: 0644, Size: info.Size()}); err != nil {
			return err
		}
		file, err := os.DirFS(dir).Open(name)
		if err != nil {
			return err
		}
		defer file.Close()
		_, err = io.Copy(archive, file)
		return err
	})
	if err != nil {
		return "", err
	}
	for _, w := range []io.Closer{archive, zipped, upload} {
		if err := w.Close(); err != nil {
			return "", err
		}
	}
	return object, nil
}
