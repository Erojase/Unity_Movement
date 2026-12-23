using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;

public class PlayerCompileTests
{
    [Test]
    public void PlayerScripts_Compile()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var settings = new ScriptCompilationSettings
        {
            target = target,
            group = BuildPipeline.GetBuildTargetGroup(target)
        };

        var result = PlayerBuildInterface.CompilePlayerScripts(settings, Path.Combine("Temp", "PlayerCompileTest"));

        Assert.IsNotNull(result.assemblies, "Player script compilation produced no assemblies");
        Assert.IsTrue(result.assemblies.Any(a => a.EndsWith("Game.dll")), "Game.dll missing from player compilation");
    }
}
