using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using TcOpen.Inxton.Input;
using TcOpen.Inxton.TcoAbbRobotics.Wpf.Properties;
using Vortex.Connector.ValueTypes;


namespace TcoAbbRobotics
{
    /// <summary>
    /// One row of the zone table: the permission the PLC sends and the 'free' signal of the robot.
    /// The view computes the violation itself (not free and not allowed), so it does not depend
    /// on the application calling CheckZoneViolation.
    /// </summary>
    public class TcoAbbRW_v_8_2_xZone : INotifyPropertyChanged
    {
        private bool isViolated;

        public TcoAbbRW_v_8_2_xZone(int number, OnlinerBool entryAllowed, OnlinerBool free)
        {
            Number = number;
            EntryAllowed = entryAllowed;
            Free = free;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public int Number { get; }

        public OnlinerBool EntryAllowed { get; }

        public OnlinerBool Free { get; }

        /// <summary>
        /// The robot is in the zone (not free) and the entry is not allowed.
        /// </summary>
        public bool IsViolated
        {
            get => isViolated;
            private set
            {
                if (isViolated == value)
                {
                    return;
                }

                isViolated = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsViolated)));
            }
        }

        /// <summary>
        /// Starts watching both signals; reading Cyclic also puts them into the cyclic reading.
        /// The signals notify a change the same way the bindings of the views get it (PropertyChanged).
        /// </summary>
        internal void Watch()
        {
            EntryAllowed.PropertyChanged += OnSignalChanged;
            Free.PropertyChanged += OnSignalChanged;
            Evaluate();
        }

        internal void Unwatch()
        {
            EntryAllowed.PropertyChanged -= OnSignalChanged;
            Free.PropertyChanged -= OnSignalChanged;
        }

        private void OnSignalChanged(object sender, PropertyChangedEventArgs args)
        {
            Evaluate();
        }

        private void Evaluate()
        {
            IsViolated = !Free.Cyclic && !EntryAllowed.Cyclic;
        }
    }

    public class TcoAbbRW_v_8_2_xServiceViewModel : TcoAbbRoboticsBaseServiceViewModel<TcoAbbRW_v_8_2_x>
    {
        private const int ZonesInColumn = 16;
        private const int MaxZonesOnButton = 5;

        private bool isAnyZoneViolated;
        private string violatedZones = string.Empty;
        private Window zonesWindow;

        public TcoAbbRW_v_8_2_xServiceViewModel():base()
        {
            ShowZonesCommand = new RelayCommand(a => ShowZones());
            UpdateZones();
        }

        public override object Model
        {
            get => base.Model;
            set
            {
                base.Model = value;
                UpdateZones();
                OnPropertyChanged(nameof(DiscardMovementTask));
                OnPropertyChanged(nameof(ResetAllOutputsTask));
                OnPropertyChanged(nameof(HasAdditionalTasks));
            }
        }

        public override bool HasZones => true;

        public override ICommand ShowZonesCommand { get; }

        public override bool IsAnyZoneViolated => isAnyZoneViolated;

        public override string ViolatedZones => violatedZones;

        public override object DiscardMovementTask => Component?._discardMovementTask;

        public override object ResetAllOutputsTask => Component?._resetAllOutputsTask;

        /// <summary>
        /// All zones.
        /// </summary>
        public ObservableCollection<TcoAbbRW_v_8_2_xZone> Zones { get; } = new ObservableCollection<TcoAbbRW_v_8_2_xZone>();

        /// <summary>
        /// Zones 0..15, the left table.
        /// </summary>
        public ObservableCollection<TcoAbbRW_v_8_2_xZone> ZonesLeft { get; } = new ObservableCollection<TcoAbbRW_v_8_2_xZone>();

        /// <summary>
        /// Zones 16..31, the right table.
        /// </summary>
        public ObservableCollection<TcoAbbRW_v_8_2_xZone> ZonesRight { get; } = new ObservableCollection<TcoAbbRW_v_8_2_xZone>();

        private void UpdateZones()
        {
            foreach (var zone in Zones)
            {
                zone.PropertyChanged -= OnZoneChanged;
                zone.Unwatch();
            }

            Zones.Clear();
            ZonesLeft.Clear();
            ZonesRight.Clear();

            var allowed = Component?._control?.ZoneEntryAllowed;
            var free = Component?._status?.State?.ZoneFree;
            if (allowed != null && free != null)
            {
                for (var i = 0; i < allowed.Length && i < free.Length; i++)
                {
                    var zone = new TcoAbbRW_v_8_2_xZone(i, allowed[i], free[i]);
                    zone.PropertyChanged += OnZoneChanged;
                    zone.Watch();
                    Zones.Add(zone);
                    if (i < ZonesInColumn)
                    {
                        ZonesLeft.Add(zone);
                    }
                    else
                    {
                        ZonesRight.Add(zone);
                    }
                }
            }

            UpdateViolation();
        }

        private void OnZoneChanged(object sender, PropertyChangedEventArgs e)
        {
            UpdateViolation();
        }

        private void UpdateViolation()
        {
            // The signals change on the thread of the connector; the zones are created on the UI thread.
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(new Action(UpdateViolation));
                return;
            }

            var violated = Zones.Where(p => p.IsViolated).Select(p => p.Number.ToString()).ToArray();
            // The button stays short: the window lists every zone.
            violatedZones = violated.Length > MaxZonesOnButton
                ? string.Join(", ", violated.Take(MaxZonesOnButton)) + ", ..."
                : string.Join(", ", violated);
            isAnyZoneViolated = violated.Length > 0;
            OnPropertyChanged(nameof(ViolatedZones));
            OnPropertyChanged(nameof(IsAnyZoneViolated));
        }

        /// <summary>
        /// Opens the window with the zones; when it is already open, brings it to the front.
        /// </summary>
        private void ShowZones()
        {
            if (zonesWindow != null)
            {
                if (zonesWindow.WindowState == WindowState.Minimized)
                {
                    zonesWindow.WindowState = WindowState.Normal;
                }

                zonesWindow.Activate();
                return;
            }

            zonesWindow = new Window
            {
                Title = $"{Component?.AttributeName} - {strings.Zones}",
                Content = new TcoAbbRW_v_8_2_xZonesView { DataContext = this },
                SizeToContent = SizeToContent.WidthAndHeight,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ShowInTaskbar = false,
                Owner = Application.Current?.MainWindow,
            };
            zonesWindow.Closed += (s, e) => zonesWindow = null;
            zonesWindow.Show();
        }
    }

    public class TcoAbbRW_v_8_2_xViewModel : TcoAbbRW_v_8_2_xServiceViewModel
    { }
}
