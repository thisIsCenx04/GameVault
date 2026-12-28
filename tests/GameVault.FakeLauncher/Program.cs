if (args is ["game"])
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
    while (!File.Exists("stop"))
        await Task.Delay(25, timeout.Token);
    return 0;
}

if (args is not ["launch", "--profile", var profile])
    return 1;

await File.WriteAllTextAsync("received", profile);
return profile == "fail" ? 7 : 0;
