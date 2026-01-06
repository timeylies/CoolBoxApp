using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CoolBoxApp.Models;
using CoolBoxApp.Services;
using System.Windows.Input;
using MessageBox = System.Windows.MessageBox;

namespace CoolBoxApp.ViewModels
{
    public class ActionEditViewModel : ObservableObject
    {
        private readonly IActionsStore _store;

        public event EventHandler<bool>? RequestClose;

        public ActionEditViewModel(IActionsStore store)
        {
            _store = store;
            SaveCommand = new RelayCommand(OnSave);
            CancelCommand = new RelayCommand(OnCancel);
        }

        private int _index = -1;
        public int Index
        {
            get => _index;
            private set => SetProperty(ref _index, value);
        }

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        private string? _shortName;
        public string? ShortName
        {
            get => _shortName;
            set => SetProperty(ref _shortName, value);
        }

        private string _actionToExecute = string.Empty;
        public string ActionToExecute
        {
            get => _actionToExecute;
            set => SetProperty(ref _actionToExecute, value);
        }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public void Initialize(int index)
        {
            Index = index;

            if (index >= 0 && index < _store.Entries.Count)
            {
                var existing = _store.Entries[index];
                Name = existing.Name;
                ShortName = existing.ShortName;
                ActionToExecute = existing.ActionToExecute;
            }
            else
            {
                Name = string.Empty;
                ShortName = string.Empty;
                ActionToExecute = string.Empty;
            }
        }

        private void OnSave()
        {
            if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(ShortName) || string.IsNullOrWhiteSpace(ActionToExecute))
            {
                MessageBox.Show("One of the fields is empty!");
                return;
            }

            if (Index > -1 && Index < _store.Entries.Count)
            {
                // Replace the item so the UI updates reliably
                var replaced = new ActionItem
                {
                    ActionNumber = Index + 1,
                    Name = Name,
                    ShortName = ShortName,
                    ActionToExecute = ActionToExecute
                };
                _store.Entries[Index] = replaced;
            }
            else
            {
                var newItem = new ActionItem
                {
                    ActionNumber = _store.Entries.Count + 1,
                    Name = Name,
                    ShortName = ShortName,
                    ActionToExecute = ActionToExecute
                };
                _store.Entries.Add(newItem);
            }

            RequestClose?.Invoke(this, true);
        }

        private void OnCancel()
        {
            RequestClose?.Invoke(this, false);
        }
    }
}