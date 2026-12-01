package com.elect3.mobdev.personalfinance.ui.components

import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.semantics.*
import androidx.compose.ui.unit.dp
import com.elect3.mobdev.personalfinance.R
import com.elect3.mobdev.personalfinance.ui.theme.LocalOwliShapes
import com.elect3.mobdev.personalfinance.ui.theme.LocalOwliTypography

@Composable
fun feedbackColors(kind: FeedbackKind): Pair<Color, Color> {
    val colors = feedbackPalette(kind, MaterialTheme.colorScheme.background.luminance() < .5f)
    return Color(colors.background) to Color(colors.foreground)
}

/** Semantic status alongside text and an icon; brand colors remain navigation/action colors. */
@Composable
fun FeedbackMessage(text: String, kind: FeedbackKind, modifier: Modifier = Modifier) {
    val (background, foreground) = feedbackColors(kind)
    Surface(modifier.fillMaxWidth().semantics(mergeDescendants = true) { liveRegion = LiveRegionMode.Polite },
        shape = LocalOwliShapes.current.alert, color = background, contentColor = foreground) {
        Row(Modifier.padding(12.dp), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
            Icon(painterResource(when (kind) {
                FeedbackKind.Success -> R.drawable.ic_cat_check
                FeedbackKind.Error, FeedbackKind.Warning -> R.drawable.ic_owli_alert
                FeedbackKind.Information -> R.drawable.ic_cat_info
            }), null, Modifier.size(18.dp), tint = foreground)
            Text(text, color = foreground, style = LocalOwliTypography.current.caption)
        }
    }
}
