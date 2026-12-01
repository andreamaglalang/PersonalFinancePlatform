package com.elect3.mobdev.personalfinance.data.remote

import com.elect3.mobdev.personalfinance.domain.model.TransactionType
import com.elect3.mobdev.personalfinance.domain.repository.CategoryDraft
import com.google.gson.JsonParser
import org.junit.Assert.*
import org.junit.Test

class CategoryCustomizationTransportTest {
    private val draft=CategoryDraft("Example",TransactionType.Expense,"#123ABC")
    @Test fun oldStyleDraftOmitsIconInsteadOfErasingServerPreference() {
        assertFalse(JsonParser.parseString(CategoryWriteJson.encode(draft)).asJsonObject.has("iconKey"))
    }
    @Test fun automaticModeSerializesExplicitNull() {
        val json=JsonParser.parseString(CategoryWriteJson.encode(draft.copy(iconKeySpecified=true))).asJsonObject
        assertTrue(json.has("iconKey"));assertTrue(json["iconKey"].isJsonNull)
    }
    @Test fun manualModeSerializesOnlyPublicContractFields() {
        val json=JsonParser.parseString(CategoryWriteJson.encode(draft.copy(iconKey="pill",iconKeySpecified=true,importIconIfMissing=true))).asJsonObject
        assertEquals("pill",json["iconKey"].asString)
        assertEquals(setOf("name","type","colorHEX","isActive","iconKey"),json.keySet())
    }
    @Test fun importReadsAuthoritativeServerChoiceAndUpdatedFields() {
        val reply="""{"categoryId":7,"name":"Server rename","type":"Income","colorHEX":"#FFFFFF","isActive":false,"isSystemDefault":false,"iconKey":"star"}"""
        val result=FinanceJson.category(reply,draft.copy(iconKey="pill",iconKeySpecified=true,importIconIfMissing=true),7)
        assertEquals("Server rename",result.name);assertEquals("star",result.iconKey);assertFalse(result.isActive)
    }
    @Test fun newNormalSaveCannotFalselySucceedAgainstOldApi() {
        val reply="""{"categoryId":7,"name":"Example","type":"Expense","colorHEX":"#123ABC","isActive":true,"isSystemDefault":false}"""
        assertThrows(IllegalArgumentException::class.java) { FinanceJson.category(reply,draft.copy(iconKey="pill",iconKeySpecified=true),7) }
    }
    @Test fun importRejectsMalformedAuthoritativeColor() {
        val reply="""{"categoryId":7,"name":"Example","type":"Expense","colorHEX":"invalid","isActive":true,"isSystemDefault":false,"iconKey":"pill"}"""
        assertThrows(IllegalArgumentException::class.java) { FinanceJson.category(reply,draft.copy(iconKey="pill",iconKeySpecified=true,importIconIfMissing=true),7) }
    }
}
