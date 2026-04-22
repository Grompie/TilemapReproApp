using TilemapReproApp;

try
{
    using var game = new TilemapReproGame();
    game.Run();
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception);
    throw;
}