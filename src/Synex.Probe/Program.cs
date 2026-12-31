using Synex.Probe;

var options = ProbeOptions.Parse(args);

if (options is null)
{
    Console.Error.WriteLine(ProbeOptions.Usage);
    return 1;
}

Console.WriteLine(ProbeScanner.BuildReport(options));
return 0;
