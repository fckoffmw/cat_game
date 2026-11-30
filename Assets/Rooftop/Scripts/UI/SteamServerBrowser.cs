using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rooftop.UI
{
    public sealed class SteamServerBrowser : MonoBehaviour
    {
        internal const string ProjectTag = "rooftop_catgame_pr7";
        internal const string BuildTag = "build_pr7_v1";

        [SerializeField] Button searchButton;
        [SerializeField] Button joinButton;
        [SerializeField] Button backButton;
        [SerializeField] Button rowTemplate;
        [SerializeField] ScrollRect results;
        [SerializeField] TMP_Text status;

        readonly IServerDirectory directory = new PreviewServerDirectory();
        readonly List<Button> rows = new();
        CancellationTokenSource search;
        ServerListing selection;

        void OnEnable()
        {
            ClearResults();
            searchButton.interactable = true;
            status.richText = false;
            status.text = "Нажмите кнопку поиска.";
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(searchButton.gameObject);
        }

        void OnDisable()
        {
            var pending = search;
            search = null;
            pending?.Cancel();
        }

        public async void Search()
        {
            if (!isActiveAndEnabled || search != null) return;
            using var request = new CancellationTokenSource();
            search = request;
            ClearResults();
            searchButton.interactable = false;
            status.text = "Поиск серверов…";

            try
            {
                var servers = await directory.SearchAsync(request.Token);
                if (search != request) return;
                foreach (var server in servers)
                    if (server.Tags.Contains(ProjectTag) && server.Tags.Contains(BuildTag)) AddRow(server);
                status.text = rows.Count == 0 ? "Подходящих серверов нет." : $"Серверов найдено: {rows.Count}";
                results.verticalNormalizedPosition = 1;
            }
            catch (OperationCanceledException) when (request.IsCancellationRequested) { }
            catch (Exception error)
            {
                if (search != request) return;
                Debug.LogException(error, this);
                status.text = "Не удалось найти серверы. Повторите поиск.";
            }
            finally
            {
                if (search == request)
                {
                    search = null;
                    searchButton.interactable = true;
                }
            }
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
            selection = server;
            joinButton.interactable = !server.IsFull;
            status.text = server.IsFull ? "Сервер заполнен." : $"Выбран сервер {server.Name}.";
            if (EventSystem.current && joinButton.interactable)
                EventSystem.current.SetSelectedGameObject(joinButton.gameObject);
        }

        public void PreviewJoin()
        {
            if (selection == null || selection.IsFull) return;
            status.text = $"Тестовый адрес: {selection.Host}:{selection.GamePort}.\nПодключение не выполняется.";
        }

        public void SetBackAction(UnityEngine.Events.UnityAction goBack) => backButton.onClick.AddListener(goBack);
    }
}
