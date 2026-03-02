@echo off
setlocal

echo Building nanobot-csharp...
dotnet build -c Release

if %errorlevel% neq 0 (
    echo Build failed!
    exit /b 1
)

echo Running tests...
dotnet test

if %errorlevel% neq 0 (
    echo Tests failed!
    exit /b 1
)

echo Build and tests completed successfully!