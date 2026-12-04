using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>
    /// Izgara / konveyör / dock / kuyruk konumlarını dünya koordinatına çevirir.
    /// Izgara koordinatında y aşağı doğru artar; dünya koordinatında y yukarı.
    /// </summary>
    public class Layout
    {
        public readonly int Width, Height, DockSlots, QueueColumns;
        private readonly Vector2 _gridCenter = new Vector2(0f, 2.5f);

        public const float DockGap = 1.6f;        // konveyörün alt kenarı ile dock arası
        public const float QueueGap = 1.5f;       // dock ile kuyruk arası
        public const float QueueRowSpacing = 1.05f;
        public const float QueueColSpacing = 1.4f;
        public const int VisibleQueueRows = 3;

        public Layout(int width, int height, int dockSlots, int queueColumns)
        {
            Width = width; Height = height; DockSlots = dockSlots; QueueColumns = queueColumns;
        }

        public Vector3 GridToWorld(float x, float y)
        {
            return new Vector3(
                _gridCenter.x + x - (Width - 1) / 2f,
                _gridCenter.y + (Height - 1) / 2f - y,
                0f);
        }

        public float ConveyorBottomY { get { return GridToWorld(0, Height).y; } }
        public float DockY { get { return ConveyorBottomY - DockGap; } }
        public float QueueTopY { get { return DockY - QueueGap; } }

        public Vector3 DockSlotToWorld(int slot, int slotCount)
        {
            return new Vector3((slot - (slotCount - 1) / 2f) * 1.1f, DockY, 0f);
        }

        public Vector3 QueueToWorld(int column, int row)
        {
            return new Vector3((column - (QueueColumns - 1) / 2f) * QueueColSpacing, QueueTopY - row * QueueRowSpacing, 0f);
        }

        /// <summary>Kameranın tüm oyunu göstermesi için gereken dünya sınırları.</summary>
        public Bounds WorldBounds()
        {
            var b = new Bounds(GridToWorld(-1, -1), Vector3.zero);
            b.Encapsulate(GridToWorld(Width, Height));
            b.Encapsulate(QueueToWorld(0, VisibleQueueRows - 1) + new Vector3(-1, -1, 0));
            b.Encapsulate(QueueToWorld(QueueColumns - 1, 0) + new Vector3(1, 0, 0));
            b.Encapsulate(DockSlotToWorld(0, DockSlots + 2) + Vector3.left);
            b.Encapsulate(DockSlotToWorld(DockSlots + 1, DockSlots + 2) + Vector3.right);
            b.Expand(new Vector3(0.6f, 0.6f, 0f)); // kenar payı (HUD alanını kamera ayırır, bkz. GameController.FitCamera)
            return b;
        }
    }
}
