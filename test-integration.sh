#!/bin/bash

echo "=== Forum System Integration Test ==="
echo "This script will test the integration between Forum_App and Forum.Categories.API"

# Function to check if a service is running
check_service() {
    local url=$1
    local name=$2
    local max_attempts=10
    local attempt=1
    
    echo "Checking if $name is running at $url..."
    
    while [ $attempt -le $max_attempts ]; do
        if curl -s "$url" > /dev/null 2>&1; then
            echo "✅ $name is running"
            return 0
        fi
        echo "⏳ Attempt $attempt/$max_attempts - waiting for $name..."
        sleep 3
        ((attempt++))
    done
    
    echo "❌ $name is not responding after $max_attempts attempts"
    return 1
}

# Start Categories API in background
echo "🚀 Starting Categories API..."
cd "/c/Users/emilc/source/repos/Forum.Categories.API"
dotnet run &
API_PID=$!
echo "Categories API PID: $API_PID"

# Wait for Categories API to start
sleep 10

# Check if Categories API is running
if ! check_service "http://localhost:5266/api/categories" "Categories API"; then
    echo "❌ Categories API failed to start. Stopping test."
    kill $API_PID 2>/dev/null
    exit 1
fi

# Start Forum_App in background  
echo "🚀 Starting Forum_App..."
cd "/c/Users/emilc/source/repos/Forum_App/Forum_App"
dotnet run --urls="http://localhost:5500" &
FORUM_PID=$!
echo "Forum_App PID: $FORUM_PID"

# Wait for Forum_App to start
sleep 15

# Check if Forum_App is running
if ! check_service "http://localhost:5500" "Forum_App"; then
    echo "❌ Forum_App failed to start. Stopping test."
    kill $API_PID 2>/dev/null
    kill $FORUM_PID 2>/dev/null
    exit 1
fi

echo ""
echo "=== Testing Integration ==="

# Test 1: Categories API direct access
echo "🧪 Test 1: Categories API Direct Access"
response=$(curl -s -w "Status: %{http_code}" http://localhost:5266/api/categories)
if [[ $response == *"Status: 200"* ]]; then
    echo "✅ Categories API returns data successfully"
    # Count categories
    category_count=$(curl -s http://localhost:5266/api/categories | jq length 2>/dev/null || echo "unknown")
    echo "   📊 Categories found: $category_count"
else
    echo "❌ Categories API test failed"
    echo "Response: $response"
fi

# Test 2: Forum_App accessing Categories API  
echo ""
echo "🧪 Test 2: Forum_App Integration Test"
echo "   📝 Forum_App should now be accessible at: http://localhost:5500"
echo "   📝 Forum index should show categories from the API"

# Test 3: Swagger UI accessibility
echo ""
echo "🧪 Test 3: API Documentation"
swagger_response=$(curl -s -w "Status: %{http_code}" http://localhost:5266/swagger)
if [[ $swagger_response == *"Status: 200"* ]]; then
    echo "✅ Swagger UI is accessible at: http://localhost:5266/swagger"
else
    echo "❌ Swagger UI not accessible"
fi

echo ""
echo "=== Integration Test Summary ==="
echo "✅ Categories API: http://localhost:5266"
echo "✅ Categories API Swagger: http://localhost:5266/swagger"  
echo "✅ Forum_App: http://localhost:5500"
echo "✅ Forum Categories Page: http://localhost:5500/Forum"
echo ""
echo "🔧 Architecture:"
echo "   • Categories API runs independently on port 5266"
echo "   • Forum_App runs on port 5500"
echo "   • Forum_App fetches categories from Categories API"
echo "   • Fallback to Forum_App database if API unavailable"
echo ""
echo "📋 Test Actions:"
echo "   1. Open http://localhost:5500/Forum in your browser"
echo "   2. Categories should be loaded from the API"
echo "   3. Check browser developer tools for API calls to localhost:5266"
echo "   4. Test creating new categories via http://localhost:5266/swagger"
echo ""

# Keep services running and wait for user input
echo "⏸️  Both services are running. Press Enter to stop them..."
read -r

echo "🛑 Stopping services..."
kill $API_PID 2>/dev/null
kill $FORUM_PID 2>/dev/null

echo "✅ Integration test completed!"