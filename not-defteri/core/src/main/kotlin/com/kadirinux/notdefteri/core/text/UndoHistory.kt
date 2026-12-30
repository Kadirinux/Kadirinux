package com.kadirinux.notdefteri.core.text

/**
 * Geri al/yinele geçmişi. Kısa aralıklarla gelen harfler tek adımda birleştirilir;
 * aksi halde "geri al" her basışta yalnızca bir harf silerdi.
 */
class UndoHistory<T>(initial: T, private val mergeWindowMs: Long = 800, private val maxSize: Int = 200) {
    private val past = ArrayDeque<T>()
    private val future = ArrayDeque<T>()
    private var lastRecordedAt = Long.MIN_VALUE / 2

    var current: T = initial
        private set
    val canUndo: Boolean get() = past.isNotEmpty()
    val canRedo: Boolean get() = future.isNotEmpty()

    fun record(value: T, nowMs: Long, mergeable: Boolean = true) {
        if (value == current) return
        val merge = mergeable && canUndo && nowMs - lastRecordedAt < mergeWindowMs
        if (!merge) {
            past.addLast(current)
            if (past.size > maxSize) past.removeFirst()
        }
        future.clear()
        current = value
        lastRecordedAt = if (mergeable) nowMs else Long.MIN_VALUE / 2
    }

    fun undo(): T? = past.removeLastOrNull()?.also {
        future.addLast(current)
        current = it
        lastRecordedAt = Long.MIN_VALUE / 2
    }

    fun redo(): T? = future.removeLastOrNull()?.also {
        past.addLast(current)
        current = it
        lastRecordedAt = Long.MIN_VALUE / 2
    }
}
