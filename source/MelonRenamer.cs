//using Shoko.Plugin.Abstractions;
//using Shoko.Plugin.Abstractions.DataModels;
//using Shoko.Plugin.Abstractions.Attributes;
//using Shoko.Plugin.Abstractions.Events;
using Microsoft.Extensions.Logging;
using Shoko.Abstractions.Metadata;
using Shoko.Abstractions.Extensions;
using Shoko.Abstractions.Metadata.Enums;
using Shoko.Abstractions.Plugin;
using Shoko.Abstractions.Video;
using Shoko.Abstractions.Video.Relocation;
using Shoko.Abstractions.Video.Enums;
using System;
using System.IO;
using System.Linq;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Renamer.Melon;

public class MyRenamer : IRelocationProvider
{
    // Be careful when using Nuget (NLog had to be installed for this project).
    // Shoko already has and configures NLog, so it's safe to use, but other things may not be
    private readonly ILogger<MyRenamer> _logger;
    public string Name => "MelonRenamer";
    public string Description => "Melon Custom Renamer (Linux), heavily inspired by CazzarRenamer";
    public bool SupportsMoving => true;
    public bool SupportsRenaming => true;

    public MyRenamer(ILogger<MyRenamer> logger)
    {
        _logger = logger;
    }

    public RelocationResult GetPath(RelocationContext args)
    {
        try {
            var filename = GetFilename(args);
            if (string.IsNullOrEmpty(filename)) return new RelocationResult { Error = new RelocationError("Filename is empty") };
            var destination = GetDestination(args);
            if (destination == default) return new RelocationResult { Error = new RelocationError("Destination is empty") };

            return new RelocationResult
            {
                FileName = filename,
                Path = destination.subfolder,
                ManagedFolder = destination.destination
            };
        }
        catch (Exception e)
        {
            // Log the error. We like to know when stuff breaks.
            _logger.LogError(e, $"Unable to get new filename for {args.File.FileName}");
            return new RelocationResult
            {
                Error = new RelocationError($"Unable to get new filename for {args.File.FileName}", e)
            };
        }
    }

    


    public string GetFilename(RelocationContext args)
    {
        StringBuilder name = new StringBuilder();

        var anime = args.Series.FirstOrDefault();
        if (anime == null) return null;
        var episode = args.Episodes.FirstOrDefault();
        if (episode == null) return null;
        var video = args.File.Video;
        if (video == null) return null;
        var file = args.File;
        if (file == null) return null;

        if (video?.ReleaseInfo?.Group?.Name != null)
            name.Append($"[{video.ReleaseInfo.Group.ShortName}] ");

        name.Append($"{anime.PreferredTitle?.Value}");

        if (anime.Type != AnimeType.Movie)
        {
            string paddedEpisodeNumber = null;

            switch (episode.Type)
            {
                case EpisodeType.Episode:
                    paddedEpisodeNumber = episode.EpisodeNumber.ToString().PadLeft(anime.EpisodeCounts.Episodes.ToString().Length, '0');
                    break;
                case EpisodeType.Credits:
                    paddedEpisodeNumber = "C" + episode.EpisodeNumber.ToString().PadLeft(anime.EpisodeCounts.Credits.ToString().Length, '0');
                    break;
                case EpisodeType.Special:
                    paddedEpisodeNumber = "S" + episode.EpisodeNumber.ToString().PadLeft(anime.EpisodeCounts.Specials.ToString().Length, '0');
                    break;
                case EpisodeType.Trailer:
                    paddedEpisodeNumber = "T" + episode.EpisodeNumber.ToString().PadLeft(anime.EpisodeCounts.Trailers.ToString().Length, '0');
                    break;
                case EpisodeType.Parody:
                    paddedEpisodeNumber = "P" + episode.EpisodeNumber.ToString().PadLeft(anime.EpisodeCounts.Parodies.ToString().Length, '0');
                    break;
                case EpisodeType.Other:
                    paddedEpisodeNumber = "O" + episode.EpisodeNumber.ToString().PadLeft(anime.EpisodeCounts.Others.ToString().Length, '0');
                    break;
            }

            name.Append($" - {paddedEpisodeNumber}");

        }

        name.Append($" ({video?.MediaInfo?.VideoStream?.Width}x{video?.MediaInfo?.VideoStream?.Height}");
        if (video?.ReleaseInfo?.Source != null && (video?.ReleaseInfo?.Source == ReleaseSource.DVD || video?.ReleaseInfo?.Source == ReleaseSource.BluRay))
            name.Append($" {video?.ReleaseInfo?.Source}");

        //name.Append($" {video?.MediaInfo?.VideoStream.Codec}".Replace("\\", "").Replace("/", "").TrimEnd());

        if (video?.MediaInfo?.VideoStream?.BitDepth == 10)
            name.Append(" 10bit");
        name.Append(')');

        if (video?.ReleaseInfo?.IsCensored ?? false) name.Append(" [CEN]");

        //name.Append($" [{video?.Hashes?.Type.ToUpper()}]");
        name.Append($" [{video?.Hashes.FirstOrDefault(x => x.Type.Equals("CRC32", StringComparison.OrdinalIgnoreCase))?.Value}]");
        name.Append($"{Path.GetExtension(file.FileName)}");

        _logger.LogInformation($"MelonRenamer :: GetFilename|FileName - {name}");
        return StringExtensions.ReplaceInvalidPathCharacters(name.ToString());
    }

    public (IManagedFolder? destination, string? subfolder) GetDestination(RelocationContext args)
    {
        var anime = args.Series.FirstOrDefault();
        IManagedFolder destination_folder;
        foreach (IManagedFolder folder in args.AvailableFolders)
            if (folder.DropFolderType.HasFlag(DropFolderType.Destination))
            {
                string destination_path;
                if (anime?.Restricted == true)
                    if (anime?.Type == AnimeType.Movie)
                        destination_path = "/data/media/hentai-movies/";
                    else
                        destination_path = "/data/media/hentai/";
                else
                    if (anime?.Type == AnimeType.Movie)
                    destination_path = "/data/media/anime-movies/";
                else
                    destination_path = "/data/media/anime-series/";

                var title = anime?.PreferredTitle;
                if (folder.Path == destination_path)
                {
                    destination_folder = folder;
                    _logger.LogInformation($"MelonRenamer :: destination_folder FOUND - {destination_folder.Path}");
                    //_logger.LogInformation($"MelonRenamer :: GetDestination|Subfolder Title - {string.Concat(anime?.PreferredTitle.ToString().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c))}");
                    _logger.LogInformation($"MelonRenamer :: GetDestination|Subfolder Title - {StringExtensions.ReplaceInvalidPathCharacters(anime?.PreferredTitle?.Value)}");
                    return (destination_folder, StringExtensions.ReplaceInvalidPathCharacters(anime?.PreferredTitle?.Value));
                }
            }
        return (null, null);
    }
}