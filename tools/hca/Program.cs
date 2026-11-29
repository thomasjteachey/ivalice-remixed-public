// HCA for the remaster's music (tools/music.py): encode a WAV with a loop, or decode an HCA to a WAV.
//   hca encode IN.wav OUT.hca LOOP_START LOOP_END [BITRATE]
//   hca decode IN.hca OUT.wav
using VGAudio.Codecs.CriHca;
using VGAudio.Containers.Hca;
using VGAudio.Containers.Wave;
using VGAudio.Formats.Pcm16;

if (args.Length >= 3 && args[0] == "encode")
{
    var audio = new WaveReader().Read(File.ReadAllBytes(args[1]));
    if (args.Length >= 5)
    {
        var pcm = audio.GetFormat<Pcm16Format>();
        audio = new VGAudio.Formats.AudioData(pcm.WithLoop(true, int.Parse(args[3]), int.Parse(args[4])));
    }
    var config = new HcaConfiguration { Quality = CriHcaQuality.Highest, LimitBitrate = false,
                                        Bitrate = args.Length >= 6 ? int.Parse(args[5]) : 235000 };
    File.WriteAllBytes(args[2], new HcaWriter { Configuration = config }.GetFile(audio));
}
else if (args.Length >= 3 && args[0] == "decode")
{
    var audio = new HcaReader().Read(File.ReadAllBytes(args[1]));
    File.WriteAllBytes(args[2], new WaveWriter().GetFile(audio));
}
else
{
    Console.Error.WriteLine("hca encode IN.wav OUT.hca [LOOP_START LOOP_END [BITRATE]] | hca decode IN.hca OUT.wav");
    return 1;
}
return 0;
