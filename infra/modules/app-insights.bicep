@description('Application Insights resource name.')
param name string

@description('Azure region.')
param location string

@description('Resource id of the Log Analytics workspace that backs the component.')
param logAnalyticsWorkspaceId string

@description('Tags applied to the component.')
param tags object = {}

resource component 'Microsoft.Insights/components@2020-02-02' = {
  name: name
  location: location
  kind: 'web'
  tags: tags
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalyticsWorkspaceId
    IngestionMode: 'LogAnalytics'
    DisableIpMasking: false
    publicNetworkAccessForIngestion: 'Enabled'
    publicNetworkAccessForQuery: 'Enabled'
  }
}

output id string = component.id
output name string = component.name
output connectionString string = component.properties.ConnectionString
