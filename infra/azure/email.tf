# Correo transaccional (recuperacion de contrasena): Azure Communication Services Email con dominio administrado por Azure
# (remitente DoNotReply@<guid>.azurecomm.net, SPF y DKIM ya resueltos, sin DNS propio). Apagado por defecto: sin
# var.email_enabled no existe ningun recurso y la API cae a Resend o a "sin envio".

locals {
  email_on = var.email_enabled
}

resource "azurerm_communication_service" "mail" {
  count               = local.email_on ? 1 : 0
  name                = "acs-petmate-${var.name_suffix}"
  resource_group_name = data.azurerm_resource_group.app.name
  data_location       = var.email_data_location
  tags                = local.tags
}

resource "azurerm_email_communication_service" "mail" {
  count               = local.email_on ? 1 : 0
  name                = "acse-petmate-${var.name_suffix}"
  resource_group_name = data.azurerm_resource_group.app.name
  data_location       = var.email_data_location
  tags                = local.tags
}

resource "azurerm_email_communication_service_domain" "mail" {
  count             = local.email_on ? 1 : 0
  name              = "AzureManagedDomain"
  email_service_id  = azurerm_email_communication_service.mail[0].id
  domain_management = "AzureManaged"
  tags              = local.tags
}

resource "azurerm_communication_service_email_domain_association" "mail" {
  count                    = local.email_on ? 1 : 0
  communication_service_id = azurerm_communication_service.mail[0].id
  email_service_domain_id  = azurerm_email_communication_service_domain.mail[0].id
}
