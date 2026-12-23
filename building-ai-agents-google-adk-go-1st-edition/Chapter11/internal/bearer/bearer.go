package bearer

import (
	"crypto/subtle"
	"errors"
	"net/http"
	"os"
)

// SharedToken reads A2A_SHARED_TOKEN. A program that serves or calls agents
// stops at startup without it.
func SharedToken() (string, error) {
	token := os.Getenv("A2A_SHARED_TOKEN")
	if token == "" {
		return "", errors.New("A2A_SHARED_TOKEN is not set")
	}
	return token, nil
}

// RequireToken passes a request on only when it carries the shared token.
func RequireToken(token string, next http.Handler) http.Handler {
	want := []byte("Bearer " + token)
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		got := []byte(r.Header.Get("Authorization"))
		if token == "" || subtle.ConstantTimeCompare(got, want) != 1 {
			http.Error(w, "unauthorized", http.StatusUnauthorized)
			return
		}
		next.ServeHTTP(w, r)
	})
}
