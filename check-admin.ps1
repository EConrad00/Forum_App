# PowerShell script to check if admin user exists
# Connect to your SQL Server database and check for admin user

$serverName = ".\SQLEXPRESS"
$databaseName = "ForumAppDB"

try {
    # Check if admin user exists
    $query = @"
    SELECT u.Email, u.DisplayName, r.Name as Role
    FROM AspNetUsers u
    LEFT JOIN AspNetUserRoles ur ON u.Id = ur.UserId
    LEFT JOIN AspNetRoles r ON ur.RoleId = r.Id
    WHERE u.Email = 'admin@forum.com'
"@

    Write-Host "Checking for admin user in database..." -ForegroundColor Yellow
    Write-Host "Server: $serverName" -ForegroundColor Cyan
    Write-Host "Database: $databaseName" -ForegroundColor Cyan
    Write-Host ""
    
    # Use SqlCmd if available
    $result = sqlcmd -S $serverName -d $databaseName -Q $query -h -1
    
    if ($result -and $result.Length -gt 0) {
        Write-Host "Admin user found:" -ForegroundColor Green
        Write-Host $result
    } else {
        Write-Host "No admin user found!" -ForegroundColor Red
        Write-Host ""
        Write-Host "To create the admin user:" -ForegroundColor Yellow
        Write-Host "1. Start your Forum_App application" -ForegroundColor White
        Write-Host "2. The seeding process should automatically create admin@forum.com" -ForegroundColor White
        Write-Host "3. Use password: Admin123!" -ForegroundColor White
    }
} catch {
    Write-Host "Error connecting to database: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "Manual check - Try logging in with:" -ForegroundColor Yellow
    Write-Host "Email: admin@forum.com" -ForegroundColor White
    Write-Host "Password: Admin123!" -ForegroundColor White
}

Write-Host ""
Write-Host "If the admin user doesn't exist, restart your Forum_App to trigger the seeding process." -ForegroundColor Cyan