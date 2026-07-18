using CctvSimulator.Models;

namespace CctvSimulator.Services;

public interface IScenarioLoader
{
    ScenarioConfig LoadFromFile(string path);
}
