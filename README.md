# Square Blog

ASP.NET Core Web API + Angular frontend blog site with MongoDB.

## Structure
- Server/SquareBlog.Api
- Client

## Topics
- Tech
- AI
- Software Development
- Car
- Sports
- Geography
- Politics
- Economy

## Run backend
```powershell
cd Server\SquareBlog.Api
dotnet run
```

API runs on `http://localhost:5145` and seeds MongoDB automatically on first run.

## Run frontend
```powershell
cd Client
npm.cmd start
```

Angular dev server runs on `http://localhost:4200` and proxies `/api` calls to the backend.

## Visual Studio 2022
Open `SquareBlog.sln`, set `SquareBlog.Api` as the startup project if needed, then click the green Run button on the `https` profile.

## Main API endpoints
- `GET /api/home`
- `GET /api/posts`
- `GET /api/posts?category=Tech`
- `POST /api/posts`
- `PUT /api/posts/{id}`
- `DELETE /api/posts/{id}`
