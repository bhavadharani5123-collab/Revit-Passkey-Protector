using System;
using System.Collections.Concurrent;
using Autodesk.Revit.UI;

namespace Passkey_Protector.Infrastructure
{
    /// <summary>
    /// Queues Revit-thread actions (transactions, selections) and fires them
    /// via an ExternalEvent so WPF can safely drive Revit from a non-API thread.
    /// </summary>
    public sealed class RevitEventBroker : IExternalEventHandler
    {
        private static RevitEventBroker?  _instance;
        private static ExternalEvent?     _event;
        private readonly ConcurrentQueue<Action<UIApplication>> _queue = new();

        public static RevitEventBroker Instance => _instance ??= new RevitEventBroker();

        public static void Initialize()
        {
            if (_event == null)
            {
                _instance = new RevitEventBroker();
                _event    = ExternalEvent.Create(_instance);
            }
        }

        public void Enqueue(Action<UIApplication> work)
        {
            _queue.Enqueue(work);
            _event?.Raise();
        }

        public void Execute(UIApplication app)
        {
            while (_queue.TryDequeue(out var work))
            {
                try { work(app); }
                catch (Exception ex)
                {
                    Autodesk.Revit.UI.TaskDialog.Show("Passkey Protector – Error", ex.Message);
                }
            }
        }

        public string GetName() => "Passkey Protector Event Broker";
    }
}
