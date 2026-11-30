@description('Azure SQL logical server name (must be globally unique).')
param name string

@description('Azure region.')
param location string

@description('SQL administrator login.')
param administratorLogin string

@description('SQL administrator password. Never commit it.')
@secure()
param administratorPassword string

@description('Database created on the server.')
param databaseName string = 'Customers'

@description('Tags applied to every resource.')
param tags object = {}

resource server 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: name
  location: location
  tags: tags
  properties: {
    administratorLogin: administratorLogin
    administratorLoginPassword: administratorPassword
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource database 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: server
  name: databaseName
  location: location
  tags: tags
  sku: {
    // Serverless keeps the demo cheap while still scaling for a portfolio load test.
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 1
  }
  properties: {
    collation: 'SQL_Latin1_General_CP1_CI_AS'
    minCapacity: json('0.5')
    autoPauseDelay: 60
    zoneRedundant: false
  }
}

// Allow Azure services (App Service outbound IPs are dynamic) to reach the server.
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: server
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

output id string = server.id
output fullyQualifiedDomainName string = server.properties.fullyQualifiedDomainName
output databaseName string = database.name
output databaseId string = database.id
