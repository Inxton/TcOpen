using System.Collections.ObjectModel;
using Vortex.Connector.ValueTypes;


namespace TcoAbbRobotics
{
    /// <summary>
    /// One row of the zone table: the permission the PLC sends and the 'free' signal of the robot.
    /// The view computes the violation itself (not free and not allowed), so it does not depend
    /// on the application calling CheckZoneViolation.
    /// </summary>
    public class TcoAbbRW_v_8_2_xZone
    {
        public TcoAbbRW_v_8_2_xZone(int number, OnlinerBool entryAllowed, OnlinerBool free)
        {
            Number = number;
            EntryAllowed = entryAllowed;
            Free = free;
        }

        public int Number { get; }

        public OnlinerBool EntryAllowed { get; }

        public OnlinerBool Free { get; }
    }

    public class TcoAbbRW_v_8_2_xServiceViewModel : TcoAbbRoboticsBaseServiceViewModel<TcoAbbRW_v_8_2_x>
    {
        private const int ZonesInColumn = 16;

        public TcoAbbRW_v_8_2_xServiceViewModel():base()
        {
            UpdateZones();
        }

        public override object Model
        {
            get => base.Model;
            set
            {
                base.Model = value;
                UpdateZones();
            }
        }

        /// <summary>
        /// All zones, for the violation badges.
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
            Zones.Clear();
            ZonesLeft.Clear();
            ZonesRight.Clear();

            var allowed = Component?._control?.ZoneEntryAllowed;
            var free = Component?._status?.State?.ZoneFree;
            if (allowed == null || free == null)
            {
                return;
            }

            for (var i = 0; i < allowed.Length && i < free.Length; i++)
            {
                var zone = new TcoAbbRW_v_8_2_xZone(i, allowed[i], free[i]);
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
    }

    public class TcoAbbRW_v_8_2_xViewModel : TcoAbbRW_v_8_2_xServiceViewModel
    { }
}