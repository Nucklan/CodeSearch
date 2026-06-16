#!/bin/bash

echo "=== Running Pre-Commit Check ==="

# 1. Compile project
echo "Building project..."
dotnet build /workspaces/CodeSearch/CodeSearch.csproj > /dev/null
if [ $? -ne 0 ]; then
    echo "❌ Build failed! Commit aborted."
    exit 1
fi
echo "✅ Build succeeded."

# 2. Run tests
echo "Running tests..."
dotnet test /workspaces/CodeSearch/Tests/Tests.csproj > /dev/null
if [ $? -ne 0 ]; then
    echo "❌ Tests failed! Commit aborted."
    exit 1
fi
echo "✅ All tests passed."

# 3. Check documentation status
echo "Checking documentation status..."
# Find if there are any staged changes in code directories
CODE_CHANGES=$(git diff --cached --name-only | grep -E '^(Controller/|Models/|Services/|Program\.cs)')
DOCS_CHANGES=$(git diff --cached --name-only | grep -E '^(doc/|docs/)')

if [ -n "$CODE_CHANGES" ] && [ -z "$DOCS_CHANGES" ]; then
    echo "⚠️ WARNING: You modified code files but didn't update any files in the doc/ or docs/ directory."
    echo "Please ensure the API documentation is up-to-date."
fi

echo "=== Pre-Commit Check Succeeded ==="
exit 0
