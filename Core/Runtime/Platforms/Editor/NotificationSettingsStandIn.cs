using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Notification {
    internal sealed class NotificationSettingsStandIn : PlatformStandIn {
        protected override Place Position => Place.Full;
        protected override Color Background => Look.IsDark ? Color.black : Color.white;
        protected override void Back() { Close(); }

        protected override VisualElement Draw() {
            var back = IconButton(new StandInIcon(StandInIcon.Mark.Back, 22, Look.Ink), Close);
            var title = Text(Application.productName, 34, Look.Ink);
            Pad(title, 28, 20);
            var label = Text("Show notifications", 20, Look.Ink, true);
            label.style.flexGrow = label.style.flexShrink = 1;
            var allowed = NotificationSimulation.Permission is NotificationPermission.Allowed;
            var toggle = Button("", 0, Color.clear, allowed ? new Color(0, .48f, .87f) : new Color(.22f, .22f, .22f), 30, 15, () => {
                NotificationSimulation.ChangePermission(allowed ? NotificationPermission.Denied : NotificationPermission.Allowed);
                Redraw();
            });
            toggle.style.width = 50;
            toggle.style.minWidth = 50;
            var knob = new VisualElement { pickingMode = PickingMode.Ignore };
            knob.style.width = knob.style.height = 24;
            knob.style.marginLeft = allowed ? 22 : 4;
            knob.style.backgroundColor = Color.white;
            Round(knob, 12, 12);
            toggle.Add(knob);
            var row = Row(label, toggle);
            Pad(row, 28, 20);
            var rule = Line(Look.Rule);
            rule.style.marginLeft = rule.style.marginRight = 28;
            var page = Column(back, title, row, rule);
            page.style.flexGrow = 1;
            return page;
        }
    }
}