using AniLink.Api.Data.Downloads;
using AniLink.Api.Exceptions.Downloads;

namespace AniLink.Api.Services;

public sealed class MediaOrganizer(ILogger<MediaOrganizer> logger)
{
    private const string InfoName = "info.txt";

    private static readonly string[] VideoExtensions = [".mkv", ".mp4"];

    private static readonly string[] IgnoredExtensions = [".md5", ".download", ".url", ".uri"];

    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private static readonly string[] SampleFolders = ["sample", "samples"];

    public IReadOnlyList<string> Organize(Workspace workspace, MediaItem item)
    {
        var output = workspace.OutputDirectory(item);

        var unpacked = Directory.Exists(output)
            ? Directory.EnumerateFiles(output, "*", Workspace.FilesWithoutLinks).ToList()
            : [];

        var bySample = unpacked.ToLookup(file => IsSample(Path.GetRelativePath(output, file)));
        var files = bySample[false].ToList();

        var videos = files.Where(file => VideoExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)).ToList();

        if (videos.Count == 0) throw new MediaOrganizationException("The archive contains no .mkv or .mp4 file.");
        if (videos.Count > 1) throw new MediaOrganizationException($"The archive contains {videos.Count} video files, but exactly one was expected.");

        var video = videos[0];
        var notes = files.Where(file => string.Equals(Path.GetExtension(file), ".nfo", StringComparison.OrdinalIgnoreCase)).ToList();

        var note = notes.FirstOrDefault(file => string.Equals(Path.GetFileNameWithoutExtension(file), Path.GetFileNameWithoutExtension(video), StringComparison.OrdinalIgnoreCase))
                   ?? (notes.Count == 1 ? notes[0] : null);

        var infos = files.Where(file => string.Equals(Path.GetFileName(file), InfoName, StringComparison.OrdinalIgnoreCase)).ToList();
        var info = infos.Count == 1 ? infos[0] : null;
        var infoTarget = workspace.TargetPath(item, ".txt");

        var moves = new List<(string From, string To)> { (video, workspace.TargetPath(item, Path.GetExtension(video).ToLowerInvariant())) };
        if (note is not null) moves.Add((note, workspace.TargetPath(item, ".nfo")));

        if (info is not null)
        {
            if (File.Exists(infoTarget)) logger.LogInformation("The info.txt of {Item} stays in the output, because {Target} exists already", item.LogLabel, Path.GetFileName(infoTarget));
            else moves.Add((info, infoTarget));
        }

        foreach (var (_, target) in moves)
        {
            if (File.Exists(target)) throw new MediaOrganizationException($"{Path.GetFileName(target)} already exists in {workspace.Root}.");
        }

        foreach (var (from, to) in moves) File.Move(from, to);

        var videoName = Path.GetFileNameWithoutExtension(video);
        Delete(files.Where(file => IsIgnored(file, videoName)).Concat(bySample[true]));

        logger.LogInformation("Organized {Item} into {Files}", item.LogLabel, string.Join(", ", moves.Select(move => Path.GetFileName(move.To))));

        return [.. moves.Select(move => Path.GetFileName(move.To))];
    }

    private static bool IsSample(string relativePath)
    {
        var folders = Path.GetDirectoryName(relativePath)?.Split(Path.DirectorySeparatorChar) ?? [];

        return folders.Any(folder => SampleFolders.Contains(folder, StringComparer.OrdinalIgnoreCase));
    }

    private static bool IsIgnored(string file, string videoName)
    {
        var extension = Path.GetExtension(file);

        if (IgnoredExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)) return true;

        return ImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
               && string.Equals(Path.GetFileNameWithoutExtension(file), videoName, StringComparison.OrdinalIgnoreCase);
    }

    private static void Delete(IEnumerable<string> files)
    {
        foreach (var file in files)
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A file that cannot be deleted stays in output/ with the rest, so nothing is lost and the item is not failed for it
            }
        }
    }
}