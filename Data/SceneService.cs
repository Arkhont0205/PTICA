namespace PTICA.Data;

public sealed class SceneService
{
    private readonly SemaphoreSlim _loading = new(1, 1);
    private SceneData? _scene;

    public async Task<SceneData> PreloadAsync()
    {
        await _loading.WaitAsync();
        try
        {
            if (_scene != null) return _scene;
            _scene = await LoadOrCreateAsync();
            if (!ScenePaths.Exists(ScenePaths.Default))
                await SceneSerializer.SaveAsync(_scene, ScenePaths.Default);
            return _scene;
        }
        finally
        {
            _loading.Release();
        }
    }

    public async Task<SceneData> GetSceneAsync()
    {
        if (_scene != null) return _scene;
        return await PreloadAsync();
    }

    private static async Task<SceneData> LoadOrCreateAsync()
    {
        return await SceneSerializer.LoadAsync(ScenePaths.Default)
            ?? SceneData.CreateDefault();
    }
}
