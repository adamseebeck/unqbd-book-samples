FROM golang:1.27 AS build
ENV GOTOOLCHAIN=auto
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY . .
RUN CGO_ENABLED=0 go build -o /incidentops ./cmd/incidentops

FROM gcr.io/distroless/static-debian13:nonroot
WORKDIR /app
COPY --from=build /incidentops ./
COPY --from=build /src/config ./config
ENTRYPOINT ["/app/incidentops"]
