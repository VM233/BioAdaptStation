"""Install the project's pinned Unity CLI packages and Unity 2022 Pipeline port.

The upstream package is downloaded from Unity and checked before extraction.
Only the official Pipeline package is embedded; VM packages remain remote Git pins.
"""

import argparse
import datetime
import hashlib
import json
from pathlib import Path
import re
import shutil
import tarfile
import urllib.request


PIPELINE_VERSION = "0.8.0-exp.1"
PIPELINE_SHA1 = "62c08c808737255821f3449466689a527a2eea50"
PIPELINE_SHA256 = "29fbb6689963fd37b19b7bcafae55ca4d36f87af251c63be39428c668437e74a"
PIPELINE_URL = (
    "https://download.packages.unity.com/com.unity.pipeline/-/"
    f"com.unity.pipeline-{PIPELINE_VERSION}.tgz"
)
PINS = {
    "com.unity.pipeline": PIPELINE_VERSION,
    "com.unity.inputsystem": "1.17.0",
    "com.unity.test-framework": "1.4.6",
    "com.vm233.unity-automation": (
        "https://github.com/VM233/VMUnityAutomation.git#"
        "529083b53848af595d1e28c51d35eff78d7919c9"
    ),
    "com.vm233.unity-pipeline": (
        "https://github.com/VM233/VMUnityPipeline.git#"
        "041cf829ff69b06506ba279765b90b069cb5632a"
    ),
}


def write_text(path, value):
    path.write_text(value, encoding="utf-8", newline="\n")


def write_json(path, value):
    write_text(path, json.dumps(value, indent=2, ensure_ascii=False) + "\n")


def replace_once(path, before, after):
    source = path.read_text(encoding="utf-8")
    if source.count(before) != 1:
        raise RuntimeError(f"Upstream patch context changed: {path.name}")
    write_text(path, source.replace(before, after, 1))


def convert_plugin_metadata(path):
    source = path.read_text(encoding="utf-8")
    if "  serializedVersion: 3\n" not in source:
        raise RuntimeError(f"Unexpected DLL importer version: {path.name}")
    head, platforms = source.split("  platformData:\n", 1)
    platforms, tail = platforms.split("  userData:", 1)
    blocks = re.findall(r"^    (\w+):\n((?:      .*\n)*)", platforms, re.MULTILINE)
    if not blocks or "".join(f"    {name}:\n{body}" for name, body in blocks) != platforms:
        raise RuntimeError(f"Unexpected platform metadata: {path.name}")
    converted = []
    for name, body in blocks:
        category = {"Any": "Any", "Editor": "Editor", "WindowsStoreApps": "Windows Store Apps"}.get(name, "Standalone")
        platform = "" if name == "Any" else name
        converted.append(f"  - first:\n      {category}: {platform}\n    second:\n{body}")
    write_text(
        path,
        head.replace("  serializedVersion: 3\n", "  serializedVersion: 2\n")
        + "  platformData:\n" + "".join(converted) + "  userData:" + tail,
    )


def adapt_analytics(path):
    """Keep upstream reporting semantics using Unity 2022's native analytics API."""
    replace_once(
        path,
        "        internal static Action<IAnalytic> s_Send = analytic => EditorAnalytics.SendAnalytic(analytic);",
        "#if UNITY_2023_2_OR_NEWER\n"
        "        internal static Action<IAnalytic> s_Send = analytic => EditorAnalytics.SendAnalytic(analytic);\n"
        "#else\n"
        "        internal static Action<object> s_Send = SendLegacyAnalytic;\n\n"
        "        static void SendLegacyAnalytic(object analytic)\n"
        "        {\n"
        "            if (!EditorAnalytics.enabled)\n"
        "                return;\n"
        "            string eventName;\n"
        "            int eventsPerHour;\n"
        "            object data;\n"
        "            Exception error;\n"
        "            if (analytic is SessionStartedAnalytic started)\n"
        "            {\n"
        "                eventName = SessionStartedEventName;\n"
        "                eventsPerHour = SessionEventsPerHour;\n"
        "                if (!started.TryGatherData(out data, out error)) return;\n"
        "            }\n"
        "            else if (analytic is SessionStoppedAnalytic stopped)\n"
        "            {\n"
        "                eventName = SessionStoppedEventName;\n"
        "                eventsPerHour = SessionEventsPerHour;\n"
        "                if (!stopped.TryGatherData(out data, out error)) return;\n"
        "            }\n"
        "            else if (analytic is CommandExecutedAnalytic command)\n"
        "            {\n"
        "                eventName = CommandExecutedEventName;\n"
        "                eventsPerHour = CommandEventsPerHour;\n"
        "                if (!command.TryGatherData(out data, out error)) return;\n"
        "            }\n"
        "            else return;\n"
        "            if (EditorAnalytics.RegisterEventWithLimit(eventName, eventsPerHour, MaxElements, VendorKey) == AnalyticsResult.Ok)\n"
        "                EditorAnalytics.SendEventWithLimit(eventName, data);\n"
        "        }\n"
        "#endif",
    )
    for name in ("SessionStarted", "CommandExecuted", "SessionStopped"):
        replace_once(
            path,
            f"        internal struct {name}Data : IAnalytic.IData",
            f"        internal struct {name}Data\n#if UNITY_2023_2_OR_NEWER\n            : IAnalytic.IData\n#endif",
        )
        limit = "CommandEventsPerHour" if name == "CommandExecuted" else "SessionEventsPerHour"
        attribute = (
            f"        [AnalyticInfo(eventName: {name}EventName, vendorKey: VendorKey,\n"
            f"            maxEventsPerHour: {limit}, maxNumberOfElements: MaxElements)]"
        )
        replace_once(path, attribute, "#if UNITY_2023_2_OR_NEWER\n" + attribute + "\n#endif")
        replace_once(
            path,
            f"        internal class {name}Analytic : IAnalytic",
            f"        internal class {name}Analytic\n#if UNITY_2023_2_OR_NEWER\n            : IAnalytic\n#endif",
        )
    source = path.read_text(encoding="utf-8")
    declaration = "            public bool TryGatherData(out IAnalytic.IData data, out Exception error)"
    if source.count(declaration) != 3:
        raise RuntimeError("Unexpected upstream analytics data declarations")
    write_text(path, source.replace(
        declaration,
        "#if UNITY_2023_2_OR_NEWER\n" + declaration + "\n#else\n"
        "            public bool TryGatherData(out object data, out Exception error)\n#endif",
    ))


def adapt_console_counts(path):
    replace_once(
        path,
        "            ConsoleWindowUtility.consoleLogsChanged -= OnConsoleLogsChanged;\n"
        "            ConsoleWindowUtility.consoleLogsChanged += OnConsoleLogsChanged;",
        "#if UNITY_6000_0_OR_NEWER\n"
        "            ConsoleWindowUtility.consoleLogsChanged -= OnConsoleLogsChanged;\n"
        "            ConsoleWindowUtility.consoleLogsChanged += OnConsoleLogsChanged;\n#endif",
    )
    replace_once(
        path,
        "            ConsoleWindowUtility.GetConsoleLogCounts(out var errors, out var warnings, out var logs);",
        "            GetConsoleLogCounts(out var errors, out var warnings, out var logs);",
    )
    replace_once(
        path,
        "        static void Sample()\n        {",
        "        static void GetConsoleLogCounts(out int errors, out int warnings, out int logs)\n"
        "        {\n"
        "#if UNITY_6000_0_OR_NEWER\n"
        "            ConsoleWindowUtility.GetConsoleLogCounts(out errors, out warnings, out logs);\n"
        "#else\n"
        "            var type = Type.GetType(\"UnityEditor.LogEntries,UnityEditor\");\n"
        "            var method = type?.GetMethod(\"GetCountsByType\",\n"
        "                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |\n"
        "                System.Reflection.BindingFlags.NonPublic);\n"
        "            if (method == null)\n"
        "                throw new MissingMethodException(\"UnityEditor.LogEntries.GetCountsByType\");\n"
        "            object[] counts = { 0, 0, 0 };\n"
        "            method.Invoke(null, counts);\n"
        "            errors = (int)counts[0];\n"
        "            warnings = (int)counts[1];\n"
        "            logs = (int)counts[2];\n"
        "#endif\n"
        "        }\n\n"
        "        static void Sample()\n        {",
    )


def adapt_pipeline(package):
    metadata_path = package / "package.json"
    metadata = json.loads(metadata_path.read_text(encoding="utf-8"))
    metadata["unity"] = "2022.3"
    metadata["dependencies"]["com.unity.inputsystem"] = PINS["com.unity.inputsystem"]
    metadata["bioAdaptStationCompatibility"] = {
        "upstreamVersion": PIPELINE_VERSION,
        "patchVersion": 1,
        "targetEditor": "2022.3.62f3 (96770f904ca7)",
        "installer": "Tools/install_unity_tooling.py",
    }
    write_json(metadata_path, metadata)
    replace_once(
        package / "Editor/Commands/Assets/AssetCommands.cs",
        "using Object = UnityEngine.Object;",
        "using Object = UnityEngine.Object;\n"
        "#if !UNITY_6000_0_OR_NEWER\n"
        "using PhysicsMaterial = UnityEngine.PhysicMaterial;\n"
        "#endif",
    )
    material_path = package / "Editor/Commands/Materials/MaterialCommands.cs"
    replace_once(material_path, "RenderQueue = mat.rawRenderQueue,", "RenderQueue = GetRawRenderQueue(mat),")
    replace_once(
        material_path,
        "    static class MaterialCommands\n    {",
        "    static class MaterialCommands\n    {\n"
        "        // Preserve -1 (shader inheritance), rather than returning the effective queue.\n"
        "        static int GetRawRenderQueue(Material material)\n"
        "        {\n"
        "#if UNITY_6000_0_OR_NEWER\n"
        "            return material.rawRenderQueue;\n"
        "#else\n"
        "            using var serialized = new SerializedObject(material);\n"
        "            var property = serialized.FindProperty(\"m_CustomRenderQueue\");\n"
        "            return property != null ? property.intValue : material.renderQueue;\n"
        "#endif\n"
        "        }\n",
    )
    plugins = list((package / "Runtime/Plugins/CodeAnalysis").glob("*.dll.meta"))
    if len(plugins) != 5:
        raise RuntimeError("Expected the five upstream Roslyn DLL importer metadata files")
    for plugin in plugins:
        convert_plugin_metadata(plugin)
    adapt_analytics(package / "Editor/PipelineAnalytics.cs")
    adapt_console_counts(package / "Editor/Console/EditorConsoleGroundTruth.cs")
    # The Unity registry signature describes the original bytes, not this local port.
    signature = package / ".signature"
    if signature.is_file():
        signature.unlink()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-path", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--archive", type=Path, help="Use an already downloaded official tgz")
    args = parser.parse_args()
    project = args.project_path.resolve()
    version = (project / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
    if "m_EditorVersion: 2022.3.62f3\n" not in version or "(96770f904ca7)" not in version:
        raise RuntimeError("This port must be validated again for a different Editor version/revision")
    target = project / "Packages/com.unity.pipeline"
    if target.exists():
        raise RuntimeError("Pipeline already exists; preserve it and review before replacing")
    manifest_path = project / "Packages/manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    for name, pin in PINS.items():
        current = manifest["dependencies"].get(name)
        upgrade_test_framework = name == "com.unity.test-framework" and current == "1.1.33"
        if current is not None and current != pin and not upgrade_test_framework:
            raise RuntimeError(f"Existing dependency needs review: {name}")
        manifest["dependencies"][name] = pin
    stamp = datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    workspace = project / "Logs/ToolingInstall" / stamp
    workspace.mkdir(parents=True)
    for relative in ("Packages/manifest.json", "Packages/packages-lock.json", "ProjectSettings/ProjectVersion.txt"):
        shutil.copy2(project / relative, workspace / Path(relative).name)
    archive = args.archive.resolve() if args.archive else workspace / f"com.unity.pipeline-{PIPELINE_VERSION}.tgz"
    if args.archive is None:
        with urllib.request.urlopen(PIPELINE_URL, timeout=60) as response:
            archive.write_bytes(response.read())
    payload = archive.read_bytes()
    if hashlib.sha1(payload).hexdigest() != PIPELINE_SHA1 or hashlib.sha256(payload).hexdigest() != PIPELINE_SHA256:
        raise RuntimeError("Official Pipeline archive hash mismatch")
    staging = workspace / "staging"
    staging.mkdir()
    with tarfile.open(archive, "r:gz") as archive_file:
        for member in archive_file.getmembers():
            candidate = (staging / member.name).resolve()
            if not candidate.is_relative_to(staging.resolve()) or member.issym() or member.islnk():
                raise RuntimeError(f"Unsafe archive entry: {member.name}")
        archive_file.extractall(staging, filter="data")
    package = staging / "package"
    adapt_pipeline(package)
    receipt = {
        "upstreamUrl": PIPELINE_URL,
        "upstreamSha1": PIPELINE_SHA1,
        "upstreamSha256": PIPELINE_SHA256,
        "editorVersion": "2022.3.62f3",
        "editorRevision": "96770f904ca7",
        "pins": PINS,
        "files": {
            str(path.relative_to(package)).replace("\\", "/"): hashlib.sha256(path.read_bytes()).hexdigest()
            for path in sorted(package.rglob("*")) if path.is_file()
        },
    }
    write_json(workspace / "pipeline-port-receipt.json", receipt)
    if not target.resolve().is_relative_to((project / "Packages").resolve()):
        raise RuntimeError("Install destination is outside Packages")
    package.rename(target)
    write_json(manifest_path, manifest)
    print(json.dumps({"installed": str(target), "receipt": str(workspace / "pipeline-port-receipt.json"), "pins": PINS}, indent=2))


if __name__ == "__main__":
    main()
