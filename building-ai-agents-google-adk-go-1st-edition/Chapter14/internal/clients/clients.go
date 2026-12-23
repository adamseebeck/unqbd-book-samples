package clients

import (
	"context"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"math"
	"net"
	"net/http"
	"net/url"
	"strconv"
	"time"

	"incidentops/internal/tools"
)

type RetryConfig struct {
	MaxAttempts int
	BaseDelay   time.Duration
	MaxDelay    time.Duration
}

func ExponentialBackoff(attempt int, baseDelay, maxDelay time.Duration) time.Duration {
	if attempt <= 0 {
		return 0
	}
	delay := float64(baseDelay) * math.Pow(2, float64(attempt-1))
	if delay > float64(maxDelay) {
		delay = float64(maxDelay)
	}
	return time.Duration(delay)
}

func isRetryable(err error, statusCode int) bool {
	if statusCode >= 500 || statusCode == 429 {
		return true
	}
	var netErr net.Error // true for every error from client.Do
	return errors.As(err, &netErr)
}

type Config struct {
	AlertServiceURL   string
	RunbookServiceURL string
	HealthServiceURL  string
}

// HTTPAlertHistoryClient implements AlertHistoryClient over HTTP with retries.
type HTTPAlertHistoryClient struct {
	baseURL    string
	httpClient *http.Client
	retryCfg   RetryConfig
}

func NewHTTPAlertHistoryClient(baseURL string, retryCfg RetryConfig) *HTTPAlertHistoryClient {
	return &HTTPAlertHistoryClient{
		baseURL: baseURL,
		httpClient: &http.Client{
			Timeout: 5 * time.Second,
		},
		retryCfg: retryCfg,
	}
}

func (c *HTTPAlertHistoryClient) Query(ctx context.Context, req tools.AlertHistoryQuery) (*tools.AlertHistoryResult, error) {
	u, err := url.Parse(c.baseURL)
	if err != nil {
		return nil, fmt.Errorf("invalid base URL: %w", err)
	}
	u = u.JoinPath("api", "v1", "alerts", "history")
	q := u.Query()
	q.Set("service", req.ServiceName)
	q.Set("limit", strconv.Itoa(req.Limit))
	if !req.Since.IsZero() {
		q.Set("since", req.Since.Format(time.RFC3339))
	}
	u.RawQuery = q.Encode()

	var result tools.AlertHistoryResult
	if err := getJSON(ctx, c.httpClient, c.retryCfg, u.String(), &result); err != nil {
		return nil, err
	}
	return &result, nil
}

// getJSON sends a GET request and decodes the JSON answer into out. It retries,
// which is safe because a read changes nothing; do not reuse it for writes.
func getJSON(ctx context.Context, client *http.Client, retryCfg RetryConfig, target string, out any) error {
	var lastErr error

	for attempt := 0; attempt < retryCfg.MaxAttempts; attempt++ {
		if attempt > 0 {
			timer := time.NewTimer(ExponentialBackoff(attempt, retryCfg.BaseDelay, retryCfg.MaxDelay))
			select {
			case <-timer.C:
			case <-ctx.Done():
				timer.Stop()
				return ctx.Err()
			}
		}

		httpReq, err := http.NewRequestWithContext(ctx, "GET", target, nil)
		if err != nil {
			return fmt.Errorf("creating request: %w", err)
		}

		resp, err := client.Do(httpReq)
		if err != nil {
			lastErr = err
			if !isRetryable(err, 0) {
				return err
			}
			continue
		}

		if resp.StatusCode == http.StatusOK {
			defer resp.Body.Close()
			limited := io.LimitReader(resp.Body, 1<<20) // 1MB limit
			if err := json.NewDecoder(limited).Decode(out); err != nil {
				return fmt.Errorf("decoding response: %w", err)
			}
			return nil
		}

		resp.Body.Close()
		if isRetryable(nil, resp.StatusCode) {
			lastErr = fmt.Errorf("server error: %s", resp.Status)
			continue
		}
		return fmt.Errorf("client error: %s", resp.Status)
	}

	return fmt.Errorf("gave up after %d attempts: %w", retryCfg.MaxAttempts, lastErr)
}

// HTTPRunbookClient implements RunbookClient over HTTP with retries.
type HTTPRunbookClient struct {
	baseURL    string
	httpClient *http.Client
	retryCfg   RetryConfig
}

func NewHTTPRunbookClient(baseURL string, retryCfg RetryConfig) *HTTPRunbookClient {
	return &HTTPRunbookClient{baseURL: baseURL, httpClient: &http.Client{Timeout: 3 * time.Second}, retryCfg: retryCfg}
}

func (c *HTTPRunbookClient) Get(ctx context.Context, req tools.RunbookQuery) (*tools.Runbook, error) {
	u, err := url.Parse(c.baseURL)
	if err != nil {
		return nil, fmt.Errorf("invalid base URL: %w", err)
	}
	u = u.JoinPath("api", "v1", "runbooks", url.PathEscape(req.ServiceName), url.PathEscape(req.AlertType))

	var result tools.Runbook
	if err := getJSON(ctx, c.httpClient, c.retryCfg, u.String(), &result); err != nil {
		return nil, err
	}
	return &result, nil
}

// HTTPServiceHealthClient implements ServiceHealthClient over HTTP with retries.
type HTTPServiceHealthClient struct {
	baseURL    string
	httpClient *http.Client
	retryCfg   RetryConfig
}

func NewHTTPServiceHealthClient(baseURL string, retryCfg RetryConfig) *HTTPServiceHealthClient {
	return &HTTPServiceHealthClient{baseURL: baseURL, httpClient: &http.Client{Timeout: 2 * time.Second}, retryCfg: retryCfg}
}

func (c *HTTPServiceHealthClient) Check(ctx context.Context, req tools.ServiceHealthQuery) (*tools.ServiceHealthResult, error) {
	u, err := url.Parse(c.baseURL)
	if err != nil {
		return nil, fmt.Errorf("invalid base URL: %w", err)
	}
	u = u.JoinPath("api", "v1", "services", url.PathEscape(req.Namespace), url.PathEscape(req.ServiceName), "health")

	var result tools.ServiceHealthResult
	if err := getJSON(ctx, c.httpClient, c.retryCfg, u.String(), &result); err != nil {
		return nil, err
	}
	return &result, nil
}
