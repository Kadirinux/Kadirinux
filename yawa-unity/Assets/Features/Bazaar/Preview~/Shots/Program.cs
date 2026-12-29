string folder = args.Length > 1 ? args[0] : throw new ArgumentException("Kullanım: dotnet run -- <hedef klasör> galeri|ilk|ileri|kayip [boy]");
Directory.CreateDirectory(folder);
if (args[1] == "galeri")
{
    Gallery.Write(folder);
    return;
}

Tour.Run(folder, args[1], args.Length > 2 ? float.Parse(args[2]) : 780f);
