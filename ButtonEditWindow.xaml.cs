using System.Windows;

namespace CoolBoxApp
{
    /// <summary>
    /// Interaction logic for ButtonEditWindow.xaml
    /// </summary>
    public partial class ButtonEditWindow : Window
    {
        public ButtonEditWindow()
        {
            InitializeComponent();
            //Combobox items for the Normal Button Edit Config
            //Normal Voicemeeter
            var voicemeeterStripBus = new Dictionary<int, string>{
            {1, "Input 1"},
            {2, "Inpur 2"},
            {3, "Virtual Input 1"},
            {4, "Bus 1 (A)"},
            {5, "Virtual Bus 1 (B)"}
            };
            var voicemeeterStripFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "Solo"},
            {3, "Mono"},
            };
            var voicemeeterVirtualStripFunction = new Dictionary<int, string>{
            {1, "Mute Center"},
            {2, "Solo"},
            {3, "Mono"},
            };
            var voicemeeterBusFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "Mono"},
            };
            //Voicemeeter Banana
            var voicemeeterBananaStripBus = new Dictionary<int, string>{
            {1, "Input 1"},
            {2, "Input 2"},
            {3, "Input 3"},
            {4, "Virtual Input 1"},
            {5, "Virtual Input 2"},
            {6, "Bus A1"},
            {7, "Bus A2"},
            {8, "Bus A3"},
            {9, "Bus B1"},
            {10, "Bus B2"},
            };
            var voicemeeterBananaStripFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "Solo"},
            {3, "Mono"},
            };
            var voicemeeterBananaVirtualStripFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "Solo"},
            };
            var voicemeeterBananaBusFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "EQ"},
            {3, "Mono"},
            };
            //Voicemeeter Potato
            var voicemeeterPotatoStripBus = new Dictionary<int, string>{
            {1, "Input 1"},
            {2, "Input 2"},
            {3, "Input 3"},
            {4, "Input 4"},
            {5, "Input 5"},
            {6, "Virtual Input 1"},
            {7, "Virtual Input 2"},
            {8, "Virtual Input 3"},
            {9, "Bus A1"},
            {10, "Bus A2"},
            {11, "Bus A3"},
            {12, "Bus A4"},
            {13, "Bus A5"},
            {14, "Bus B1"},
            {15, "Bus B2"},
            {16, "Bus B3"},
            };
            var voicemeeterPotatoStripFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "Solo"},
            {3, "Mono"},
            {4, "EQ"},
            };
            var voicemeeterPotatoVirtualStripFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "Solo"},
            };
            var voicemeeterPotatoBusFunction = new Dictionary<int, string>{
            {1, "Mute"},
            {2, "EQ"},
            {3, "Mono"},
            };
        }
    }
}
