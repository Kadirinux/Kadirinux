using System;
using System.Runtime.InteropServices.JavaScript;
using Yawa.Companions.Core;

/// <summary>Tarayıcı ile Core arasındaki ince köprü. Köşeler [x, y, r, g, b, a] olarak aktarılır.</summary>
public static partial class Stage
{
    private static readonly Painter Painter = new Painter();
    private static readonly CompanionAnimator[] Animators = new CompanionAnimator[CharacterDefinition.Count];
    private static readonly CharacterArtist[] Artists = new CharacterArtist[CharacterDefinition.Count];
    private static byte[] _vertices = Array.Empty<byte>();
    private static byte[] _indices = Array.Empty<byte>();

    public static void Main() => Reset();

    [JSExport]
    public static void Reset()
    {
        for (int i = 0; i < Animators.Length; i++)
        {
            Animators[i] = new CompanionAnimator(CharacterDefinition.Get((CompanionId)i));
            Artists[i] = CharacterArtist.Create((CompanionId)i);
        }
    }

    [JSExport]
    public static void Play(int id, string reaction) => Animators[id].Play(Enum.Parse<Reaction>(reaction));

    [JSExport]
    public static void Update(int id, double deltaTime) => Animators[id].Update((float)deltaTime);

    // ------------------------------------------------ oyundaki sahne yönetmeni (CompanionStage)

    private sealed class Progress : ITutorialProgress
    {
        public int NextStep { get; set; }
    }

    private static CompanionStage _stage = new CompanionStage();
    private static TutorialRunner _tutorial = new TutorialRunner(_stage, new Progress());

    [JSExport]
    public static void SceneReset(bool reducedMotion)
    {
        _stage = new CompanionStage { ReducedMotion = reducedMotion };
        _tutorial = new TutorialRunner(_stage, new Progress());
    }

    [JSExport]
    public static void SceneShow(int id) => _stage.Show((CompanionId)id);

    [JSExport]
    public static bool SceneTap() => _stage.Tap();

    [JSExport]
    public static void ScenePoke() => _stage.Raise(CompanionEvent.Poked);

    [JSExport]
    public static void SceneLook(double x, double y) => _stage.NotifyActivity((float)x, (float)y);

    /// <summary>Oyundaki Raise çağrısının aynısı; örnek değerler önizleme içindir.</summary>
    [JSExport]
    public static void SceneRaise(string name) => _stage.Raise(Enum.Parse<CompanionEvent>(name), Sample(name));

    /// <summary>Önizlemede her düğme konuşsun diye söz sınırlarına takılmadan aynı kuralı sahneler.</summary>
    [JSExport]
    public static void SceneForce(string name, int variant)
    {
        EventRule rule = DialogueLibrary.Get(Enum.Parse<CompanionEvent>(name));
        DialogueLibrary.TryFormat(rule.Lines[variant % rule.Lines.Count], Sample(name), out string text);
        _stage.Say(new DialogueLine(rule.Speaker, text, rule.Reaction, rule.Style));
    }

    private static EventDetails Sample(string name) => new EventDetails()
        .With(Slot.Item, "Elma").With(Slot.Person, "Çağla").With(Slot.Brand, "Işık Çarşı").With(Slot.Days, 3)
        .With(Slot.Price, name == nameof(CompanionEvent.BigLoss) ? 640 : 12.5).With(Slot.BoughtFor, 900)
        .With(Slot.Amount, name == nameof(CompanionEvent.BigLoss) ? 260 : 8);

    [JSExport]
    public static void TutorialStart() => _tutorial.Restart();

    [JSExport]
    public static void TutorialSkip() => _tutorial.Skip();

    [JSExport]
    public static void TutorialDo()
    {
        if (_tutorial.IsRunning) _tutorial.Notify(_tutorial.Current.CompletesOn);
    }

    [JSExport]
    public static void SceneUpdate(double deltaTime)
    {
        _stage.Update((float)deltaTime);
        _tutorial.Update((float)deltaTime);
    }

    [JSExport]
    public static double[] SceneState() => new double[]
    {
        (int)_stage.Active, _stage.HasBubble ? 1 : 0, _stage.BubbleOpen, _stage.BubbleScale, _stage.ShowsNext ? 1 : 0, _stage.VisibleLetters,
        _stage.Artist.HalfWidth, _stage.Artist.Height, _stage.Artist.MouthPosition.X, _stage.Artist.MouthPosition.Y,
        _tutorial.IsRunning ? _tutorial.StepIndex + 1 : 0, _tutorial.StepCount, _tutorial.IsRunning && _tutorial.Current.Line.NeedsAction ? 1 : 0,
        _stage.BubbleLift
    };

    [JSExport]
    public static string SceneText() => _stage.Line?.Text ?? string.Empty;

    [JSExport]
    public static string SceneSpeaker() => _stage.Line == null ? string.Empty : CharacterDefinition.Get(_stage.Line.Speaker).DisplayName;

    [JSExport]
    public static int SceneDraw(double unitsPerPixel)
    {
        Painter.Clear();
        Painter.PixelSize = (float)unitsPerPixel;
        _stage.Draw(Painter);
        return Export();
    }

    [JSExport]
    public static int BubbleDraw(double width, double height, double tipX, double tipY, double nameWidth, double unitsPerPixel)
    {
        Painter.Clear();
        Painter.PixelSize = (float)unitsPerPixel;
        if (_stage.Line != null)
            BubbleArtist.Draw(Painter, (float)width, (float)height, new Point((float)tipX, (float)tipY), _stage.Line.Style,
                CharacterDefinition.Get(_stage.Line.Speaker), (float)nameWidth, _stage.ShowsNext, _stage.Time);
        return Export();
    }

    [JSExport]
    public static int Draw(int id, double unitsPerPixel)
    {
        Painter.Clear();
        Painter.PixelSize = (float)unitsPerPixel;
        Artists[id].Draw(Painter, Animators[id]);
        return Export();
    }

    private static int Export()
    {
        int size = Painter.VertexCount * 24;
        if (_vertices.Length < size) _vertices = new byte[size * 2];
        Span<float> data = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(_vertices);
        for (int i = 0, k = 0; i < Painter.VertexCount; i++)
        {
            Point position = Painter.Positions[i];
            Ink color = Painter.Colors[i];
            data[k++] = position.X;
            data[k++] = position.Y;
            data[k++] = color.R;
            data[k++] = color.G;
            data[k++] = color.B;
            data[k++] = color.A;
        }

        if (_indices.Length < Painter.IndexCount * 2) _indices = new byte[Painter.IndexCount * 4];
        Buffer.BlockCopy(Painter.Indices, 0, _indices, 0, Painter.IndexCount * 2);
        return Painter.IndexCount;
    }

    [JSExport]
    [return: JSMarshalAs<JSType.MemoryView>]
    public static ArraySegment<byte> Vertices() => new ArraySegment<byte>(_vertices, 0, Painter.VertexCount * 24);

    [JSExport]
    [return: JSMarshalAs<JSType.MemoryView>]
    public static ArraySegment<byte> Indices() => new ArraySegment<byte>(_indices, 0, Painter.IndexCount * 2);
}
