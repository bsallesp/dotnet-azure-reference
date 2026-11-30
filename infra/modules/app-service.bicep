@description('Web app name (globally unique host name).')
param name string

@description('Azure region.')
param location string

@description('Application Insights connection string. Empty disables the exporter.')
param applicationInsightsConnectionString string = ''

@description('SQL connection string using Entra ID authentication.')
@secure()
param sqlConnectionString string

@description('Optional custom hostname.')
param customDomain string = ''

@description('Tags applied to every resource.')
param tags object = {}

resource plan 'Microsoft.Web/serverfarms@2022-09-01' = {
  name: 'plan-${name}'
  location: location
  tags: tags
  sku: {
    name: 'B1'
    tier: 'Basic'
    capacity: 1
  }
  kind: 'linux'
  properties: {
    reserved: true
    zoneRedundant: false
  }
}

resource site 'Microsoft.Web/sites@2022-09-01' = {
  name: name
  location: location
  tags: tags
  kind: 'linux,container'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    clientAffinityEnabled: false
    virtualNetworkSubnetId: null
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: true
      http20Enabled: true
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'APPLICATIONINSIGHTS_CONNECTION_STRING'
          value: applicationInsightsConnectionString
        }
        {
          name: 'ConnectionStrings__Sql'
          value: sqlConnectionString
        }
        {
          name: 'Database__AutoMigrate'
          value: 'true'
        }
      ]
    }
  }
}

resource customDomainBinding 'Microsoft.Web/sites/hostNameBindings@2022-09-01' = if (!empty(customDomain)) {
  parent: site
  name: customDomain
  properties: {
    siteName: site.name
    hostNameType: 'Verified'
  }
}

output id string = site.id
output name string = site.name
output defaultHostName string = site.properties.defaultHostName
output principalId string = site.identity.principalId
