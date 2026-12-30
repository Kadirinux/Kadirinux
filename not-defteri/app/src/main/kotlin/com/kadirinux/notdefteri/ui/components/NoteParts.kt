package com.kadirinux.notdefteri.ui.components

import android.graphics.Bitmap
import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Check
import androidx.compose.material.icons.rounded.FormatColorReset
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.platform.LocalInspectionMode
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.Dp
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.data.files.ImageLoader
import com.kadirinux.notdefteri.domain.model.Attachment
import com.kadirinux.notdefteri.domain.model.NoteColor
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import dagger.hilt.EntryPoint
import dagger.hilt.InstallIn
import dagger.hilt.android.EntryPointAccessors
import dagger.hilt.components.SingletonComponent

private val NoteColor.nameRes: Int
    get() = when (this) {
        NoteColor.NONE -> R.string.color_none
        NoteColor.GREEN -> R.string.color_green
        NoteColor.BLUE -> R.string.color_blue
        NoteColor.GOLD -> R.string.color_gold
        NoteColor.ORANGE -> R.string.color_orange
        NoteColor.RED -> R.string.color_red
        NoteColor.PURPLE -> R.string.color_purple
    }

/** Renk seçici. Seçim yalnızca renkle değil onay işaretiyle de gösterilir. */
@Composable
fun ColorPicker(selected: NoteColor, onSelect: (NoteColor) -> Unit) {
    val colors = LocalAppColors.current
    FlowRow(
        horizontalArrangement = Arrangement.spacedBy(Dimens.gap),
        verticalArrangement = Arrangement.spacedBy(Dimens.gap),
    ) {
        NoteColor.entries.forEach { color ->
            val tone = colors.tone(color)
            val icon = when {
                color == selected -> Icons.Rounded.Check
                color == NoteColor.NONE -> Icons.Rounded.FormatColorReset
                else -> null
            }
            ColorSwatch(tone, icon, stringResource(color.nameRes), isSelected = color == selected) { onSelect(color) }
        }
    }
}

@EntryPoint
@InstallIn(SingletonComponent::class)
interface ImageLoaderEntryPoint {
    fun imageLoader(): ImageLoader
}

/** Şifreli bir görsel eki gösterir. */
@Composable
fun AttachmentImage(attachment: Attachment, modifier: Modifier = Modifier, maxHeight: Dp, maxSizePx: Int = 512, contentScale: ContentScale = ContentScale.Crop) {
    val context = LocalContext.current
    val isPreview = LocalInspectionMode.current
    var bitmap by remember(attachment.storedName) { mutableStateOf<Bitmap?>(null) }
    LaunchedEffect(attachment.storedName, maxSizePx) {
        if (!isPreview) {
            val loader = EntryPointAccessors.fromApplication(context, ImageLoaderEntryPoint::class.java).imageLoader()
            bitmap = loader.load(attachment.storedName, maxSizePx)
        }
    }
    val shape = RoundedCornerShape(Dimens.gapLarge)
    val loaded = bitmap
    if (loaded == null) {
        Box(modifier.height(maxHeight).clip(shape).background(LocalAppColors.current.sunken))
    } else {
        Image(loaded.asImageBitmap(), attachment.displayName, modifier.height(maxHeight).clip(shape), contentScale = contentScale)
    }
}
