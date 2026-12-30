package com.kadirinux.notdefteri.ui.drawing

import android.content.Context
import android.graphics.Bitmap
import android.graphics.Canvas as AndroidCanvas
import android.graphics.Paint
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.rounded.Undo
import androidx.compose.material.icons.rounded.AutoFixNormal
import androidx.compose.material.icons.rounded.Check
import androidx.compose.material.icons.rounded.Delete
import androidx.compose.material3.Slider
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableFloatStateOf
import androidx.compose.runtime.mutableStateListOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.StrokeJoin
import androidx.compose.ui.graphics.asAndroidPath
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.toArgb
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import androidx.hilt.navigation.compose.hiltViewModel
import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import androidx.navigation.toRoute
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.data.files.AttachmentStore
import com.kadirinux.notdefteri.domain.model.AttachmentKind
import com.kadirinux.notdefteri.domain.repository.AttachmentRepository
import com.kadirinux.notdefteri.ui.components.AppScreen
import com.kadirinux.notdefteri.ui.components.ChunkyIconButton
import com.kadirinux.notdefteri.ui.components.ColorSwatch
import com.kadirinux.notdefteri.ui.components.safeBottomPadding
import com.kadirinux.notdefteri.ui.navigation.DrawingRoute
import com.kadirinux.notdefteri.ui.theme.Dimens
import com.kadirinux.notdefteri.ui.theme.LightColors
import com.kadirinux.notdefteri.ui.theme.LocalAppColors
import com.kadirinux.notdefteri.ui.theme.Tone
import dagger.hilt.android.lifecycle.HiltViewModel
import dagger.hilt.android.qualifiers.ApplicationContext
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import javax.inject.Inject

/** Parmak ya da kalemle çizilen tek bir çizgi. */
class DrawingStroke(val color: Color, val width: Float, start: Offset) {
    var points by mutableStateOf(listOf(start))

    /** Noktalar arası eğri, köşeli görünümü engeller. */
    fun toPath(): Path = Path().apply {
        val first = points.first()
        moveTo(first.x, first.y)
        if (points.size == 1) lineTo(first.x + 0.1f, first.y)
        for (index in 1 until points.size) {
            val previous = points[index - 1]
            val current = points[index]
            quadraticTo(previous.x, previous.y, (previous.x + current.x) / 2, (previous.y + current.y) / 2)
        }
        lineTo(points.last().x, points.last().y)
    }
}

@HiltViewModel
class DrawingViewModel @Inject constructor(
    savedState: SavedStateHandle,
    @param:ApplicationContext private val context: Context,
    private val files: AttachmentStore,
    private val attachments: AttachmentRepository,
) : ViewModel() {
    private val noteId = savedState.toRoute<DrawingRoute>().noteId
    val strokes = mutableStateListOf<DrawingStroke>()
    var canvasSize = IntSize.Zero
    var isSaving by mutableStateOf(false)
        private set

    fun undo() { strokes.removeLastOrNull() }

    fun save(onSaved: () -> Unit) {
        if (strokes.isEmpty() || canvasSize == IntSize.Zero) return onSaved()
        isSaving = true
        viewModelScope.launch {
            val storedName = withContext(Dispatchers.Default) {
                val bitmap = render()
                files.newName().also { name -> files.output(name).use { bitmap.compress(Bitmap.CompressFormat.PNG, 100, it) } }
            }
            attachments.add(noteId, AttachmentKind.DRAWING, storedName, context.getString(R.string.drawing) + ".png", "image/png")
            onSaved()
        }
    }

    /** Kâğıt her temada beyazdır; çizim başka cihazda da aynı görünür. */
    private fun render(): Bitmap {
        val bitmap = Bitmap.createBitmap(canvasSize.width, canvasSize.height, Bitmap.Config.ARGB_8888)
        val canvas = AndroidCanvas(bitmap).apply { drawColor(PAPER.toArgb()) }
        val paint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
            style = Paint.Style.STROKE
            strokeCap = Paint.Cap.ROUND
            strokeJoin = Paint.Join.ROUND
        }
        for (stroke in strokes) {
            paint.color = stroke.color.toArgb()
            paint.strokeWidth = stroke.width
            canvas.drawPath(stroke.toPath().asAndroidPath(), paint)
        }
        return bitmap
    }
}

private val PAPER = Color.White

private class Pen(val nameRes: Int, val tone: Tone)

private val PENS = listOf(
    Pen(R.string.color_black, Tone(LightColors.ink, Color(0xFF262626), Color.White, LightColors.ink)),
    Pen(R.string.color_blue, LightColors.blue),
    Pen(R.string.color_green, LightColors.green),
    Pen(R.string.color_red, LightColors.red),
    Pen(R.string.color_orange, LightColors.orange),
    Pen(R.string.color_purple, LightColors.purple),
)

@Composable
fun DrawingScreen(onBack: () -> Unit, viewModel: DrawingViewModel = hiltViewModel()) {
    val colors = LocalAppColors.current
    var pen by remember { mutableStateOf(PENS.first()) }
    var isEraser by remember { mutableStateOf(false) }
    var width by remember { mutableFloatStateOf(8f) }
    val shape = RoundedCornerShape(Dimens.corner)

    AppScreen(
        title = stringResource(R.string.drawing),
        onBack = onBack,
        actions = {
            ChunkyIconButton(Icons.AutoMirrored.Rounded.Undo, stringResource(R.string.undo), viewModel::undo, enabled = viewModel.strokes.isNotEmpty())
            ChunkyIconButton(Icons.Rounded.Delete, stringResource(R.string.clear), viewModel.strokes::clear, enabled = viewModel.strokes.isNotEmpty())
            ChunkyIconButton(
                Icons.Rounded.Check, stringResource(R.string.save), { viewModel.save(onBack) }, tone = colors.green, enabled = !viewModel.isSaving,
            )
        },
        bottomBar = {
            Column(Modifier.fillMaxWidth().safeBottomPadding().padding(Dimens.screenPadding)) {
                Slider(width, { width = it }, valueRange = 3f..40f)
                Row(
                    Modifier.horizontalScroll(rememberScrollState()),
                    horizontalArrangement = Arrangement.spacedBy(Dimens.gap), verticalAlignment = Alignment.CenterVertically,
                ) {
                    PENS.forEach { option ->
                        val isSelected = option == pen && !isEraser
                        ColorSwatch(option.tone, if (isSelected) Icons.Rounded.Check else null, stringResource(option.nameRes), isSelected) {
                            pen = option
                            isEraser = false
                        }
                    }
                    ChunkyIconButton(
                        Icons.Rounded.AutoFixNormal, stringResource(R.string.eraser), { isEraser = true },
                        tone = if (isEraser) colors.gold else colors.neutral,
                    )
                }
            }
        },
    ) { padding ->
        Canvas(
            Modifier.fillMaxSize().padding(padding).padding(Dimens.screenPadding).clip(shape).background(PAPER)
                .border(Dimens.border, colors.border, shape)
                .onSizeChanged { viewModel.canvasSize = it }
                .pointerInput(pen, isEraser, width) {
                    awaitEachGesture {
                        val down = awaitFirstDown()
                        down.consume()
                        val color = if (isEraser) PAPER else pen.tone.face
                        val stroke = DrawingStroke(color, (if (isEraser) width * 3 else width) * density / 2, down.position)
                        viewModel.strokes += stroke
                        while (true) {
                            val change = awaitPointerEvent().changes.firstOrNull { it.id == down.id } ?: break
                            if (!change.pressed) break
                            // Geçmiş noktalar, hızlı çizimde kareler arasında kaybolan ayrıntıyı korur.
                            stroke.points = stroke.points + change.historical.map { it.position } + change.position
                            change.consume()
                        }
                    }
                },
        ) {
            viewModel.strokes.forEach {
                drawPath(it.toPath(), it.color, style = Stroke(it.width, cap = StrokeCap.Round, join = StrokeJoin.Round))
            }
        }
    }
}
