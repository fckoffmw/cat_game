using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rooftop.UI
{
    public sealed class SteamServerBrowser : MonoBehaviour
    {
        [SerializeField] Button searchButton;
        [SerializeField] Button joinButton;
        [SerializeField] Button backButton;
        [SerializeField] Button rowTemplate;
        [SerializeField] ScrollRect results;
        [SerializeField] TMP_Text status;
        [SerializeField] TMP_Text modeLabel;

        IServerDirectory directory;
        IClientSession clientSession;
        bool previewMode;
        readonly List<Button> rows = new();
        CancellationTokenSource operation;
        ServerListing selection;
        ServerListing activeSession;
        TMP_Text joinCaption;
        internal bool OperationPending => operation != null;

        void Awake()
        {
            previewMode = Array.IndexOf(Environment.GetCommandLineArgs(), "-roofSteamPreview") >= 0;
            if (previewMode)
            {
                directory = new PreviewServerDirectory();
                clientSession = new PreviewClientSession();
            }
            else
            {
                var steamDirectory = new SteamServerDirectory();
                directory = steamDirectory;
                clientSession = new SteamClientSession(steamDirectory);
            }
        }

        void OnDestroy() => (directory as IDisposable)?.Dispose();

        void OnEnable()
        {
            joinCaption = joinButton.GetComponentInChildren<TMP_Text>();
            ClearResults();
            RefreshControls();
            status.richText = false;
            modeLabel.text = previewMode ? "Тестовый режим" : $"Поиск Steam - App ID {SteamServerManager.AppId}";
            status.text = "Нажмите кнопку поиска.";
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(searchButton.gameObject);
        }

        void OnDisable()
        {
            var pending = operation;
            operation = null;
            pending?.Cancel();
            activeSession = null;
        }

        public void Search()
        {
            if (!CanStart() || activeSession != null) return;
            ClearResults();
            RunOperation("Поиск серверов…", "Не удалось найти серверы. Повторите поиск.", async token =>
            {
                var servers = await directory.SearchAsync(token);
                token.ThrowIfCancellationRequested();
                foreach (var server in servers)
                    if (server.Tags.Contains(SteamServerManager.ProjectTag) &&
                        server.Tags.Contains(SteamServerManager.BuildTag)) AddRow(server);
                status.text = rows.Count == 0 ? "Подходящих серверов нет." : $"Серверов найдено: {rows.Count}";
                if (!previewMode) Debug.Log($"PR7 STEAM_SEARCH compatible={rows.Count} tags={SteamServerManager.ProjectTag},{SteamServerManager.BuildTag}");
                results.verticalNormalizedPosition = 1;
            });
        }

        public void JoinOrLeave()
        {
            if (!CanStart()) return;
            if (activeSession != null)
            {
                RunOperation("Выход из сессии…", "Не удалось выйти. Повторите попытку.", async token =>
                {
                    await clientSession.LeaveAsync(token);
                    token.ThrowIfCancellationRequested();
                    activeSession = null;
                    status.text = "Вы вышли из сессии. Можно войти снова.";
                });
                return;
            }

            var server = selection;
            if (server == null || server.IsFull) return;
            RunOperation("Подключение…", "Ошибка подключения. Повторите попытку.", async token =>
            {
                var result = await clientSession.JoinAsync(server, token);
                token.ThrowIfCancellationRequested();
                if (result != SessionJoinResult.Connected)
                {
                    status.text = "Сервер больше недоступен. Обновите список.";
                    selection = null;
                    return;
                }
                activeSession = server;
                var connected = previewMode ? "Тестовый вход выполнен." : "Подключение установлено.";
                status.text = $"{connected}\nАдрес: {server.Host}:{server.GamePort}";
            });
        }

        internal void ShowAfterDisconnect(string reason) =>
            status.text = string.IsNullOrWhiteSpace(reason)
                ? "Соединение завершено. Выполните поиск для повторного входа."
                : $"Соединение завершено. Выполните поиск для повторного входа.\n{reason}";

        bool CanStart() => isActiveAndEnabled && operation == null;

        async void RunOperation(string progress, string failure, Func<CancellationToken, Task> run)
        {
            using var request = new CancellationTokenSource();
            operation = request;
            status.text = progress;
            RefreshControls();
            try
            {
                await run(request.Token);
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            catch (SteamDiscoveryException error)
            {
                if (operation != request) return;
                status.text = error.Message;
                if (error.InnerException != null) Debug.LogWarning($"PR7 STEAM_CLIENT_INIT_FAILED {error.InnerException.Message}", this);
            }
            catch (Exception error)
            {
                if (operation != request) return;
                Debug.LogException(error, this);
                status.text = failure;
            }
            finally
            {
                if (operation == request)
                {
                    operation = null;
                    RefreshControls();
                }
            }
        }

        void RefreshControls()
        {
            bool waiting = operation != null;
            bool joined = activeSession != null;
            searchButton.interactable = !waiting && !joined;
            joinButton.interactable = !waiting && (joined || (selection != null && !selection.IsFull));
            backButton.interactable = !joined;
            joinCaption.text = joined ? "Выйти из сессии" : previewMode ? "Проверить вход" : "Подключиться";
            foreach (var row in rows) row.interactable = !waiting && !joined;
        }

        void ClearResults()
        {
            foreach (var row in rows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            rows.Clear();
            selection = null;
            joinButton.interactable = false;
        }

        void AddRow(ServerListing server)
        {
            var row = Instantiate(rowTemplate, results.content);
            row.name = server.Name;
            var label = row.GetComponentInChildren<TMP_Text>(true);
            string ping = server.Ping.HasValue ? $"  |  {server.Ping} мс" : "";
            label.text = $"{server.Name}  |  {server.Map}  |  {server.Players}/{server.Capacity}{ping}";
            row.onClick.AddListener(() => Select(server));
            row.gameObject.SetActive(true);
            rows.Add(row);
        }

        void Select(ServerListing server)
        {
            if (!CanStart() || activeSession != null) return;
            selection = server;
            RefreshControls();
            status.text = server.IsFull ? "Сервер заполнен." : $"Выбран сервер {server.Name}.";
            if (EventSystem.current && joinButton.interactable)
                EventSystem.current.SetSelectedGameObject(joinButton.gameObject);
        }

        public void SetBackAction(UnityEngine.Events.UnityAction goBack) => backButton.onClick.AddListener(goBack);
    }
}
