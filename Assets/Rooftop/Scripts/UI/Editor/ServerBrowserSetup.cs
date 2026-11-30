using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Rooftop.UI.Editor
{
    public static partial class UISetup
    {
        const string ServerBrowserPath = "Assets/Rooftop/Scripts/UI/SteamServerBrowser.prefab";

        public static void InstallServerBrowser()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath);
            var canvas = scene.GetRootGameObjects().Single(root => root.name == CanvasName);
            var menu = canvas.GetComponent<MainMenuUI>();
            var binding = new SerializedObject(menu).FindProperty("steamBrowser");
            if (binding.objectReferenceValue) return;

            font = PrepareFont();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ServerBrowserPath);
            if (!prefab)
            {
                var browser = CreateServerBrowser(canvas.transform);
                prefab = PrefabUtility.SaveAsPrefabAsset(browser, ServerBrowserPath);
                UnityEngine.Object.DestroyImmediate(browser);
                if (!prefab) throw new InvalidOperationException("Failed to save the Steam server browser prefab.");
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
            Bind(menu, "steamBrowser", instance.GetComponent<SteamServerBrowser>());

            var panel = (GameObject)new SerializedObject(menu).FindProperty("panel").objectReferenceValue;
            var card = (RectTransform)panel.transform.Find("Content");
            card.sizeDelta = new Vector2(card.sizeDelta.x, 570);
            var button = Button("Найти Steam-сессию", card);
            button.transform.SetSiblingIndex(1);
            UnityEventTools.AddPersistentListener(button.onClick, menu.OpenSteamBrowser);
            var localJoin = card.Find("Подключиться");
            if (localJoin) localJoin.GetComponentInChildren<TMP_Text>().text = "Подключиться локально";

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Failed to save VentRoof.");
        }

        static GameObject CreateServerBrowser(Transform parent)
        {
            var panel = Panel("SteamServerBrowser", parent, true);
            var card = Card(panel.transform, new Vector2(760, 680));
            Label("Сессии Steam", card.transform, 42, 62);
            var mode = Label("Поиск Steam", card.transform, 23, 36);
            var search = Button("Найти серверы", card.transform);
            var results = CreateServerList(card.transform);
            var status = Label("", card.transform, 22, 72);
            var join = Button("Проверить вход", card.transform);
            var back = Button("Назад", card.transform);
            var row = Button("Сервер", panel.transform);
            row.GetComponentInChildren<TMP_Text>().richText = false;
            row.gameObject.SetActive(false);

            var browser = panel.AddComponent<SteamServerBrowser>();
            Bind(browser, "searchButton", search);
            Bind(browser, "joinButton", join);
            Bind(browser, "backButton", back);
            Bind(browser, "rowTemplate", row);
            Bind(browser, "results", results);
            Bind(browser, "status", status);
            Bind(browser, "modeLabel", mode);
            UnityEventTools.AddPersistentListener(search.onClick, browser.Search);
            UnityEventTools.AddPersistentListener(join.onClick, browser.JoinOrLeave);
            panel.SetActive(false);
            return panel;
        }

        static ScrollRect CreateServerList(Transform parent)
        {
            var obj = new GameObject("ServerList", typeof(RectTransform), typeof(LayoutElement),
                typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<LayoutElement>().preferredHeight = 220;
            obj.GetComponent<Image>().color = new Color(.08f, .12f, .17f);
            var rect = (RectTransform)obj.transform;
            var content = new GameObject("Rows", typeof(RectTransform), typeof(ContentSizeFitter));
            content.transform.SetParent(rect, false);
            var contentRect = (RectTransform)content.transform;
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = Vector2.one;
            contentRect.pivot = new Vector2(.5f, 1);
            contentRect.sizeDelta = Vector2.zero;
            Layout(content, 8).childAlignment = TextAnchor.UpperCenter;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var results = obj.GetComponent<ScrollRect>();
            results.viewport = rect;
            results.content = contentRect;
            results.horizontal = false;
            results.movementType = ScrollRect.MovementType.Clamped;
            results.scrollSensitivity = 25;
            return results;
        }
    }
}
