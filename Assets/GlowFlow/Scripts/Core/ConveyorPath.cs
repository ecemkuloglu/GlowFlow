using System.Collections.Generic;

namespace GlowFlow.Core
{
    /// <summary>
    /// Konveyör, ızgaranın etrafında saat yönünde dönen kapalı bir yoldur.
    /// Koordinatlar ızgara koordinatıdır (y aşağı doğru artar); yol ızgaranın bir hücre dışında kalır.
    /// Her düğümün (Dx, Dy) yönü ızgaranın içine bakar: şişe o yönde ateş eder.
    ///
    ///   Alt kenar : y = H,  x 0 → W-1, yukarı ateş
    ///   Sağ kenar : x = W,  y H-1 → 0, sola ateş
    ///   Üst kenar : y = -1, x W-1 → 0, aşağı ateş
    ///   Sol kenar : x = -1, y 0 → H-1, sağa ateş
    /// </summary>
    public class ConveyorPath
    {
        public struct Node
        {
            public int X, Y, Dx, Dy;
            public Node(int x, int y, int dx, int dy) { X = x; Y = y; Dx = dx; Dy = dy; }
        }

        public readonly List<Node> Nodes = new List<Node>();
        public int Length { get { return Nodes.Count; } }

        public ConveyorPath(int width, int height)
        {
            for (int x = 0; x < width; x++) Nodes.Add(new Node(x, height, 0, -1));
            for (int y = height - 1; y >= 0; y--) Nodes.Add(new Node(width, y, -1, 0));
            for (int x = width - 1; x >= 0; x--) Nodes.Add(new Node(x, -1, 0, 1));
            for (int y = 0; y < height; y++) Nodes.Add(new Node(-1, y, 1, 0));
        }
    }
}
