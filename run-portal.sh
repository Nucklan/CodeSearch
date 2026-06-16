#!/bin/bash

# Create logs directory if not exists
mkdir -p logs

# Find and kill any process on port 5122 to prevent "Address already in use" crash
PID=$(lsof -t -i:5122)
if [ -n "$PID" ]; then
    echo "Found existing process on port 5122 (PID: $PID). Killing it to free the port..."
    kill -9 $PID
    sleep 1
fi

echo "Starting CodeSearch application via dotnet run..."
echo "All stdout and stderr will be saved to logs/console.log"
echo "--------------------------------------------------------"

# Run dotnet run and redirect output to log file while displaying in console
dotnet run 2>&1 | tee -a logs/console.log
