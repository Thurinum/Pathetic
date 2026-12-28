using Pathetic.EditorHost;

try
{
    EditorHostOptions options = EditorHostOptions.Parse(args);
    return await EditorHostRunner.RunAsync(options);
}
catch (EditorHostException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
