using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace ChillWithYou.TodoFocusPatcher;

public static class TodoFocusPatcher
{
    private const string PluginRelativePath =
        "BepInEx/plugins/TodoFocusMod/ChillWithYou.TodoFocusMod.dll";
    private const string HooksTypeName = "ChillWithYou.TodoFocus.ModHooks";

    public static IEnumerable<string> TargetDLLs => new[] { "Assembly-CSharp.dll" };

    public static void Patch(ref AssemblyDefinition assembly)
    {
        var assemblyDirectory = Path.GetDirectoryName(typeof(TodoFocusPatcher).Assembly.Location);
        var gameRoot = Path.GetFullPath(Path.Combine(assemblyDirectory, "..", ".."));
        var pluginPath = Path.Combine(gameRoot, PluginRelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(pluginPath))
        {
            throw new FileNotFoundException("Todo Focus plugin assembly was not found.", pluginPath);
        }

        using var pluginAssembly = AssemblyDefinition.ReadAssembly(pluginPath);
        var module = assembly.MainModule;
        var hooks = pluginAssembly.MainModule.GetType(HooksTypeName) ??
            throw new InvalidOperationException("Todo Focus hook type was not found.");

        var todoUi = FindType(module, "TodoUI");
        var timerCore = FindType(module, "Bulbul.TimerCoreService");
        var roomGameManager = FindType(module, "Bulbul.RoomGameManager");
        var pomodoroService = FindType(module, "Bulbul.PomodoroService");
        var countupService = FindType(module, "Bulbul.CountupService");
        var facilityTodo = FindType(module, "Bulbul.FacilityTodo");

        InjectAtEnd(
            FindMethod(todoUi, "Setup", 4),
            ImportHook(module, hooks, "TodoUiSetup", 2));
        InjectAtEnd(
            FindMethod(facilityTodo, "Setup", 0),
            ImportHook(module, hooks, "FacilityTodoSetup", 1));
        InjectStartGuard(
            FindMethod(pomodoroService, "StartPomodoro", 0),
            ImportHook(module, hooks, "TryAllowPomodoroStart", 1));
        InjectStartGuard(
            FindMethod(countupService, "StartCountup", 0),
            ImportHook(module, hooks, "TryAllowCountupStart", 1));
        InjectAtStart(
            FindMethod(timerCore, "CompleteTimer", 1),
            ImportHook(module, hooks, "BeforeCompleteTimer", 0));
        InjectAtStart(
            FindMethod(roomGameManager, "Update", 0),
            ImportHook(module, hooks, "OnGameUpdate", 0));
    }

    private static TypeDefinition FindType(ModuleDefinition module, string name)
    {
        return module.GetType(name) ??
            throw new InvalidOperationException("Required game type was not found: " + name);
    }

    private static MethodDefinition FindMethod(TypeDefinition type, string name, int parameterCount)
    {
        return type.Methods.SingleOrDefault(x => x.Name == name && x.Parameters.Count == parameterCount) ??
            throw new InvalidOperationException(
                $"Required method was not found: {type.FullName}.{name}/{parameterCount}");
    }

    private static MethodReference ImportHook(
        ModuleDefinition targetModule,
        TypeDefinition hooks,
        string methodName,
        int parameterCount)
    {
        var method = hooks.Methods.Single(x => x.Name == methodName && x.Parameters.Count == parameterCount);
        return targetModule.ImportReference(method);
    }

    private static void InjectAtEnd(
        MethodDefinition method,
        MethodReference hook)
    {
        var body = method.Body;
        if (body?.Instructions == null || body.Instructions.Count == 0)
        {
            throw new InvalidOperationException("Method has no IL body: " + method.FullName);
        }

        var processor = body.GetILProcessor();
        var target = body.Instructions.Last(x => x.OpCode == OpCodes.Ret);
        for (var i = 0; i < hook.Parameters.Count; i++)
        {
            processor.InsertBefore(target, processor.Create(OpCodes.Ldarg, (ushort)i));
        }

        processor.InsertBefore(target, processor.Create(OpCodes.Call, hook));
    }

    private static void InjectAtStart(MethodDefinition method, MethodReference hook)
    {
        var body = method.Body;
        if (body?.Instructions == null || body.Instructions.Count == 0)
        {
            throw new InvalidOperationException("Method has no IL body: " + method.FullName);
        }

        var processor = body.GetILProcessor();
        processor.InsertBefore(body.Instructions[0], processor.Create(OpCodes.Call, hook));
    }

    private static void InjectStartGuard(MethodDefinition method, MethodReference hook)
    {
        var body = method.Body;
        if (body?.Instructions == null || body.Instructions.Count == 0)
        {
            throw new InvalidOperationException("Method has no IL body: " + method.FullName);
        }

        var processor = body.GetILProcessor();
        var originalStart = body.Instructions[0];
        var continueOriginal = processor.Create(OpCodes.Nop);
        processor.InsertBefore(originalStart, processor.Create(OpCodes.Ldarg_0));
        processor.InsertBefore(originalStart, processor.Create(OpCodes.Call, hook));
        processor.InsertBefore(originalStart, processor.Create(OpCodes.Brtrue, continueOriginal));
        processor.InsertBefore(originalStart, processor.Create(OpCodes.Ret));
        processor.InsertBefore(originalStart, continueOriginal);
        body.MaxStackSize = Math.Max(body.MaxStackSize, 2);
    }
}
