package com.elect3.mobdev.personalfinance.ui.categories

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.elect3.mobdev.personalfinance.domain.model.TransactionType
import kotlin.math.*

internal object CategoryColorMath {
    fun valid(hex: String) = hex.matches(Regex("#[0-9A-Fa-f]{6}"))
    fun hsl(hex: String): List<Float> {
        val c = listOf(1,3,5).map { hex.substring(it,it+2).toInt(16)/255f }
        val (r,g,b)=c; val max=c.max(); val min=c.min(); val d=max-min; val l=(max+min)/2
        val h=if(d==0f) 0f else 60 * when(max) { r -> ((g-b)/d+6)%6; g -> (b-r)/d+2; else -> (r-g)/d+4 }
        return listOf(h,if(d==0f) 0f else d/(1-abs(2*l-1))*100,l*100)
    }
    fun hex(h: Float,saturation: Float,lightness: Float): String {
        val s=saturation/100; val l=lightness/100; val a=s*min(l,1-l)
        fun component(n:Int):Int { val k=(n+h/30)%12;return (255*(l-a*max(-1f,min(min(k-3,9-k),1f)))).roundToInt().coerceIn(0,255) }
        return "#%02X%02X%02X".format(component(0),component(8),component(4))
    }
    fun foreground(hex: String): Color {
        val c=listOf(1,3,5).map { hex.substring(it,it+2).toInt(16)/255.0 }.map { if(it<=.04045)it/12.92 else ((it+.055)/1.055).pow(2.4) }
        return if(.2126*c[0]+.7152*c[1]+.0722*c[2]>.179) Color.Black else Color.White
    }
}

/** Shared by the dedicated screen and inline editor; parent financial drafts are never owned here. */
@Composable
internal fun CategoryCustomizationFields(name: String, type: TransactionType, iconKey: String?, color: String?,
    enabled: Boolean, typeEnabled: Boolean, onName: (String)->Unit, onType: (TransactionType)->Unit,
    onIcon: (String?)->Unit, onColor: (String)->Unit, fallbackHex: String = CategoryCatalogData.presets.first()) {
    val resolved=iconKey?.takeIf(CategoryVisuals::isKnown) ?: CategoryVisuals.defaultIconKey(name,type)
    val hex=color?.takeIf(CategoryColorMath::valid) ?: fallbackHex.takeIf(CategoryColorMath::valid) ?: CategoryCatalogData.presets.first()
    var custom by remember { mutableStateOf(false) }
    var raw by remember(color) { mutableStateOf(color.orEmpty()) }
    var hsl by remember { mutableStateOf(CategoryColorMath.hsl(hex)) }
    LaunchedEffect(hex) {
        val converted = CategoryColorMath.hsl(hex)
        hsl = if (converted[1] == 0f) listOf(hsl[0], converted[1], converted[2]) else converted
    }
    Column(verticalArrangement=Arrangement.spacedBy(8.dp)) {
        OutlinedTextField(name,onName,enabled=enabled,label={Text("Category name")},singleLine=true,modifier=Modifier.fillMaxWidth())
        Text("Category type")
        Row { TransactionType.entries.forEach { t -> FilterChip(selected=t==type,onClick={onType(t)},enabled=enabled&&typeEnabled,label={Text(t.name)}) } }
        Text("Choose an icon",style=MaterialTheme.typography.titleSmall)
        FilterChip(selected=iconKey==null,onClick={onIcon(null)},enabled=enabled,label={Text("Automatic icon")})
        CategoryVisuals.groups.forEach { group ->
            Text(stringResource(group.title),style=MaterialTheme.typography.labelMedium)
            group.icons.chunked(6).forEach { icons ->
                Row(Modifier.fillMaxWidth(),horizontalArrangement=Arrangement.spacedBy(2.dp)) {
                    icons.forEach { icon ->
                        OutlinedIconToggleButton(checked=iconKey==icon.key,onCheckedChange={onIcon(icon.key)},enabled=enabled,modifier=Modifier.weight(1f)) {
                            Icon(painterResource(icon.drawable),stringResource(icon.label),modifier=Modifier.size(22.dp))
                        }
                    }
                    repeat(6-icons.size){Spacer(Modifier.weight(1f))}
                }
            }
        }
        Text("Choose a color",style=MaterialTheme.typography.titleSmall)
        CategoryCatalogData.presets.chunked(5).forEach { colors -> Row(Modifier.fillMaxWidth(),horizontalArrangement=Arrangement.spacedBy(8.dp)) {
            colors.forEach { value ->
                IconButton(onClick={raw=value;onColor(value)},enabled=enabled,modifier=Modifier.size(48.dp).background(categoryColor(value),CircleShape).semantics {
                    contentDescription = "Category color $value"; selected = color.equals(value,true)
                }) {
                    Text(if(color.equals(value,true)) "✓" else "",color=CategoryColorMath.foreground(value))
                }
            }
        } }
        TextButton(onClick={custom=!custom},enabled=enabled){Text("Choose Custom Color")}
        if(custom) {
            listOf("Hue","Saturation","Lightness").forEachIndexed { i,label ->
                Text(label)
                Slider(value=hsl[i],onValueChange={value ->hsl=hsl.mapIndexed { index,old ->if(index==i)value else old };val v=CategoryColorMath.hex(hsl[0],hsl[1],hsl[2]);raw=v;onColor(v)},enabled=enabled,valueRange=0f..if(i==0)360f else 100f)
            }
            OutlinedTextField(raw,onValueChange={value->raw=value;onColor(value.uppercase())},enabled=enabled,label={Text("Six-digit HEX color")},singleLine=true,isError=raw.isNotEmpty()&&!CategoryColorMath.valid(raw),supportingText={Text("#RRGGBB, for example #8B5CF6")})
        }
        Text("Live category preview",style=MaterialTheme.typography.titleSmall)
        Row(Modifier.fillMaxWidth().background(categoryColor(hex),MaterialTheme.shapes.medium).padding(16.dp),verticalAlignment=Alignment.CenterVertically,horizontalArrangement=Arrangement.spacedBy(12.dp)) {
            Icon(painterResource(CategoryVisuals.icon(resolved).drawable),null,tint=CategoryColorMath.foreground(hex))
            Text(name.ifBlank { "Category preview" },color=CategoryColorMath.foreground(hex))
        }
    }
}
