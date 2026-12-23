# Chapter 18: Deployment, Containerization, and Native AOT

- **App.slnx**: the Full Example. An API with controllers, EF Core, a Redis cache, and health checks, plus a test project, a Dockerfile, a Docker Compose file, and a GitHub Actions workflow.
- **NativeAot/Api**: the separate Minimal API from Step 6.

## What you need
- .NET 10 SDK, or Visual Studio 2026
- Docker Desktop, for the containers
- For a Native AOT publish on Windows: the Desktop development with C++ workload in Visual Studio

## Run the containers
1. Next to docker-compose.yml, create a file named .env with one line: `DB_PASSWORD=` followed by a long password that contains uppercase letters, lowercase letters, and digits.
2. Run `docker compose up --build -d`.
3. Create the database with the two commands in Step 2 of the chapter. Use the password from .env.
4. Open http://localhost:8080/healthz/ready and http://localhost:8080/api/products.

Without Docker, first create the database: in the solution folder, run `dotnet ef database update --project src/Infrastructure --startup-project src/Api` (this needs the dotnet-ef tool: `dotnet tool install --global dotnet-ef --version 10.0.*`). Then start Api from Visual Studio. It uses LocalDB and a Redis server on localhost:6379. `/healthz/live` answers without either of them.

## Run the pipeline
Copy the solution to the root of a GitHub repository. In .github/workflows/deploy.yml, replace myregistry with the name of your registry, and add ACR_USERNAME and ACR_PASSWORD as repository secrets.

The API has no authorization. Add it (Chapter 9) before you expose it.
