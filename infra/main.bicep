targetScope = 'resourceGroup'

@description('Short environment name used as a suffix on every resource (dev, staging, prod).')
@minLength(3)
@maxLength(8)
param environment string = 'dev'

@description('Azure region for all resources.')
param location string = resourceGroup().location

@description('Base name for the workload. Keep it short: Azure SQL server names must be globally unique after suffixing.')
@minLength(3)
@maxLength(24)
param workloadName string = 'dotnetref'

@description('SQL administrator login. The password is never stored in source control.')
param sqlAdminLogin string = 'sqladmin'

@description('SQL administrator password. Supply with --parameters or a Key Vault reference.')
@secure()
param sqlAdminPassword string

@description('Optional custom hostname already validated for the App Service plan.')
param customDomain string = ''

var suffix = '${workloadName}-${environment}'
var tags = {
  environment: environment
  workload: workloadName
  managedBy: 'bicep'
}

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2022-10-01' = {
  name: 'log-${suffix}'
  location: location
  tags: tags
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
    features: {
      enableLogAccessUsingOnlyResourcePermissions: true
    }
  }
}

module appInsights 'modules/app-insights.bicep' = {
  name: 'app-insights'
  params: {
    name: 'appi-${suffix}'
    location: location
    logAnalyticsWorkspaceId: logAnalytics.id
    tags: tags
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  params: {
    name: 'sql-${suffix}'
    location: location
    administratorLogin: sqlAdminLogin
    administratorPassword: sqlAdminPassword
    databaseName: 'Customers'
    tags: tags
  }
}

module appService 'modules/app-service.bicep' = {
  name: 'app-service'
  params: {
    name: 'app-${suffix}'
    location: location
    applicationInsightsConnectionString: appInsights.outputs.connectionString
    sqlConnectionString: 'Server=tcp:${sql.outputs.fullyQualifiedDomainName},1433;Database=${sql.outputs.databaseName};Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False'
    tags: tags
    customDomain: customDomain
  }
}

output apiHostName string = appService.outputs.defaultHostName
output sqlServerFqdn string = sql.outputs.fullyQualifiedDomainName
output applicationInsightsName string = appInsights.outputs.name
