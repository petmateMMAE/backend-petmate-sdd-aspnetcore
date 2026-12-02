# Asistente de IA (pm-169 a pm-177). Todo depende de var.assistant_enabled: apagado no existe ningun recurso.
# El adaptador de la API habla "chat completions" compatible con OpenAI; Azure OpenAI lo expone en /openai/v1.

locals {
  assistant_on = var.assistant_enabled
}

resource "azurerm_cognitive_account" "assistant" {
  count                         = local.assistant_on ? 1 : 0
  name                          = "oai-petmate-${var.name_suffix}"
  location                      = var.assistant_location == "" ? var.location : var.assistant_location
  resource_group_name           = data.azurerm_resource_group.app.name
  kind                          = "OpenAI"
  sku_name                      = "S0"
  custom_subdomain_name         = "petmate-${var.name_suffix}-oai"
  public_network_access_enabled = true
  tags                          = local.tags
}

resource "azurerm_cognitive_deployment" "assistant" {
  count                = local.assistant_on ? 1 : 0
  name                 = var.assistant_model_name
  cognitive_account_id = azurerm_cognitive_account.assistant[0].id

  model {
    format  = "OpenAI"
    name    = var.assistant_model_name
    version = var.assistant_model_version
  }

  sku {
    name     = "GlobalStandard"
    capacity = var.assistant_capacity
  }
}

# El despliegue se creo una vez a mano con `az` (la API de Terraform recibio un bloqueo transitorio de Azure);
# este bloque lo adopta para que el siguiente apply no intente crearlo otra vez.
import {
  for_each = local.assistant_on ? toset([var.assistant_model_name]) : toset([])
  to       = azurerm_cognitive_deployment.assistant[0]
  id       = "/subscriptions/${var.subscription_id}/resourceGroups/${var.resource_group_name}/providers/Microsoft.CognitiveServices/accounts/oai-petmate-${var.name_suffix}/deployments/${each.key}"
}
