using System.ComponentModel;
using System.Windows.Controls;

namespace TcoAbbRobotics
{
    /// <summary>
    /// Table of the zones of TcoAbbRW_v_8_2_x: entry allowed, free and violation.
    /// Shown in the window opened by the zones button of the service view.
    /// </summary>
    public partial class TcoAbbRW_v_8_2_xZonesView : UserControl
    {
        public TcoAbbRW_v_8_2_xZonesView()
        {
            if (DesignerProperties.GetIsInDesignMode(this))
            {
                this.DataContext = new TcoAbbRW_v_8_2_xServiceViewModel();
            }

            InitializeComponent();
        }
    }
}
