using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CoolBoxApp.Models
{
    public class ActionItem : INotifyPropertyChanged
    {
        private int _actionNumber;
        public required int ActionNumber
        {
            get => _actionNumber;
            set
            {
                if (_actionNumber != value)
                {
                    _actionNumber = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _name = string.Empty;
        public required string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged();
                }
            }
        }

        private string? _shortName;
        public string? ShortName
        {
            get => _shortName;
            set
            {
                if (_shortName != value)
                {
                    _shortName = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _actionToExecute = string.Empty;
        public required string ActionToExecute
        {
            get => _actionToExecute;
            set
            {
                if (_actionToExecute != value)
                {
                    _actionToExecute = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}