package com.kadirinux.notdefteri.ui.home

import android.content.Context
import androidx.annotation.StringRes
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.rounded.Book
import androidx.compose.material.icons.rounded.Checklist
import androidx.compose.material.icons.rounded.Groups
import androidx.compose.material.icons.rounded.School
import androidx.compose.material.icons.rounded.ShoppingCart
import androidx.compose.ui.graphics.vector.ImageVector
import com.kadirinux.notdefteri.R
import com.kadirinux.notdefteri.core.text.MarkdownCodec
import com.kadirinux.notdefteri.core.text.RichText
import com.kadirinux.notdefteri.domain.model.NoteColor

/** Hazır not şablonları. Gövdeler strings.xml'de Markdown olarak durur, böylece çevrilebilir. */
enum class NoteTemplate(
    val icon: ImageVector,
    val color: NoteColor,
    @param:StringRes val nameRes: Int,
    @param:StringRes private val bodyRes: Int,
    private val hasDate: Boolean,
) {
    MEETING(Icons.Rounded.Groups, NoteColor.BLUE, R.string.template_meeting, R.string.template_meeting_body, true),
    JOURNAL(Icons.Rounded.Book, NoteColor.PURPLE, R.string.template_journal, R.string.template_journal_body, true),
    SHOPPING(Icons.Rounded.ShoppingCart, NoteColor.GREEN, R.string.template_shopping, R.string.template_shopping_body, false),
    TODO(Icons.Rounded.Checklist, NoteColor.GOLD, R.string.template_todo, R.string.template_todo_body, false),
    LECTURE(Icons.Rounded.School, NoteColor.ORANGE, R.string.template_lecture, R.string.template_lecture_body, true),
    ;

    fun title(context: Context, date: String): String {
        val name = context.getString(nameRes)
        return if (hasDate) "$name - $date" else name
    }

    fun body(context: Context): RichText = MarkdownCodec.decode(context.getString(bodyRes))
}
