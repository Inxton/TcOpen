using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using Vortex.Presentation.Wpf;

namespace TcoAbbRobotics
{

    abstract public class TcoAbbRoboticsBaseServiceViewModel<T> : RenderableViewModel where T : class, new()
    {

        public TcoAbbRoboticsBaseServiceViewModel() : base()
        {
            Component = new T();


        }


        public T Component { get; internal set; }

        public override object Model
        {
            get => Component;
            set
            {
                Component = value as T;

            }
        }

        // The members below are the optional parts of the base view. The defaults mean
        // 'the component does not have it': the base view collapses the matching element.

        /// <summary>
        /// The component has zones: the base view shows the zones button in the header.
        /// </summary>
        public virtual bool HasZones => false;

        /// <summary>
        /// Opens the window with the zones.
        /// </summary>
        public virtual ICommand ShowZonesCommand => null;

        /// <summary>
        /// The robot is in a zone that is not allowed.
        /// </summary>
        public virtual bool IsAnyZoneViolated => false;

        /// <summary>
        /// Numbers of the violated zones, shown on the zones button.
        /// </summary>
        public virtual string ViolatedZones => string.Empty;

        /// <summary>
        /// Task that discards an unfinished movement; null when the component does not have it.
        /// </summary>
        public virtual object DiscardMovementTask => null;

        /// <summary>
        /// Task that resets all outputs; null when the component does not have it.
        /// </summary>
        public virtual object ResetAllOutputsTask => null;

        /// <summary>
        /// The component has at least one of the additional tasks: the base view shows their group.
        /// </summary>
        public bool HasAdditionalTasks => DiscardMovementTask != null || ResetAllOutputsTask != null;

    }

}
