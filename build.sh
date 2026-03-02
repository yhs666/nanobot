#!/bin/bash

set -e

echo "Building nanobot-csharp..."
dotnet build -c Release

echo "Running tests..."
dotnet test

echo "Build and tests completed successfully!"