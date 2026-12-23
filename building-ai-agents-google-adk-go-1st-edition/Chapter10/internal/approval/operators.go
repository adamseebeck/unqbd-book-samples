package approval

import (
	"crypto/sha256"
	"crypto/subtle"
	"errors"
	"net/http"
	"strings"
)

// OperatorTokens maps the SHA-256 hash of each operator's token to the operator's name.
type OperatorTokens map[[sha256.Size]byte]string

// LoadOperatorTokens parses a setting such as "alice:<token>,bob:<token>".
// There is no default operator: an empty setting is an error.
func LoadOperatorTokens(setting string) (OperatorTokens, error) {
	tokens := make(OperatorTokens)
	for entry := range strings.SplitSeq(setting, ",") {
		name, token, _ := strings.Cut(strings.TrimSpace(entry), ":")
		if name == "" || len(token) < 32 {
			return nil, errors.New("every operator needs a name and a token of at least 32 characters")
		}
		hash := sha256.Sum256([]byte(token))
		if _, taken := tokens[hash]; taken {
			return nil, errors.New("two operators have the same token")
		}
		tokens[hash] = name
	}
	return tokens, nil
}

// Identify returns the operator whose token the request carries. It compares
// hashes of equal length and checks every entry, so timing reveals nothing.
func (t OperatorTokens) Identify(r *http.Request) (string, bool) {
	token, ok := strings.CutPrefix(r.Header.Get("Authorization"), "Bearer ")
	if !ok {
		return "", false
	}
	given := sha256.Sum256([]byte(token))
	operator := ""
	for known, name := range t {
		if subtle.ConstantTimeCompare(given[:], known[:]) == 1 {
			operator = name
		}
	}
	return operator, operator != ""
}
