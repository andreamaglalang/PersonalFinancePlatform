package com.elect3.mobdev.personalfinance.ui.categories

import androidx.compose.runtime.*
import com.elect3.mobdev.personalfinance.domain.repository.Category
import com.elect3.mobdev.personalfinance.domain.model.TransactionType

val LocalCategoryAppearance = staticCompositionLocalOf<Map<Int, Category>> { emptyMap() }
@Composable
fun categoryAppearance(id: Int, name: String, type: TransactionType): Category =
    LocalCategoryAppearance.current[id] ?: Category(id,name,type,null,true,false)
