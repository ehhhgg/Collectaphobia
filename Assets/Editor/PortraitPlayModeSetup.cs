using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PortraitPlayModeSetup
{
    const int Width = 1080;
    const int Height = 1920;
    const string SizeName = "Phobia Portrait 1080x1920";

    static PortraitPlayModeSetup()
    {
        EditorApplication.delayCall += EnsurePortraitGameView;
    }

    static void EnsurePortraitGameView()
    {
        if (Application.isBatchMode)
            return;

        try
        {
            Type sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
            Type singletonType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            object instance = singletonType.GetProperty("instance")?.GetValue(null, null);
            if (instance == null)
                return;

            MethodInfo getGroup = sizesType.GetMethod("GetGroup");
            object group = getGroup?.Invoke(instance, new object[] { (int)GameViewSizeGroupType.Standalone });
            if (group == null)
                return;

            Type groupType = group.GetType();
            MethodInfo getBuiltinCount = groupType.GetMethod("GetBuiltinCount");
            MethodInfo getCustomCount = groupType.GetMethod("GetCustomCount");
            MethodInfo getGameViewSize = groupType.GetMethod("GetGameViewSize");
            int builtin = (int)getBuiltinCount.Invoke(group, null);
            int custom = (int)getCustomCount.Invoke(group, null);

            int foundIndex = -1;
            for (int i = 0; i < builtin + custom; i++)
            {
                object size = getGameViewSize.Invoke(group, new object[] { i });
                int width = (int)size.GetType().GetProperty("width").GetValue(size, null);
                int height = (int)size.GetType().GetProperty("height").GetValue(size, null);
                string display = (string)size.GetType().GetProperty("baseText").GetValue(size, null);
                if (width == Width && height == Height && display == SizeName)
                {
                    foundIndex = i;
                    break;
                }
            }

            if (foundIndex < 0)
            {
                Type sizeType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
                Type sizeTypeEnum = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
                ConstructorInfo ctor = sizeType.GetConstructor(new[] { sizeTypeEnum, typeof(int), typeof(int), typeof(string) });
                object size = ctor.Invoke(new object[] { 1, Width, Height, SizeName });
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                foundIndex = builtin + custom;
            }

            Type gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
            MethodInfo select = gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            select?.Invoke(gameView, new object[] { foundIndex, null });
        }
        catch (Exception)
        {
            // Game view internals can change; play mode still letterboxes to 9:16.
        }
    }
}
