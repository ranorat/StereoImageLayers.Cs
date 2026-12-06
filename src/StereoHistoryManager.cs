namespace StereoImageLayers.Cs;

public sealed class StereoHistoryManager
{
    private sealed class Snapshot
    {
        private readonly List<StereoLayer> _snapshots;

        public Snapshot(IList<StereoLayer> layers)
        {
            _snapshots = new List<StereoLayer>(layers.Count);
            foreach (var layer in layers)
            {
                _snapshots.Add(layer.Copy());
            }
        }

        public bool Matches(IList<StereoLayer> layers)
        {
            if (_snapshots.Count != layers.Count) return false;

            for (int i = 0; i < layers.Count; i++)
            {
                var s = _snapshots[i];
                var l = layers[i];
                if (s.OriginalId != l.OriginalId ||
                    !ReferenceEquals(s.LeftImg, l.LeftImg) ||
                    !ReferenceEquals(s.RightImg, l.RightImg) ||
                    s.Parallax != l.Parallax ||
                    s.OffsetX != l.OffsetX ||
                    s.OffsetY != l.OffsetY ||
                    s.Visible != l.Visible)
                {
                    return false;
                }
            }
            return true;
        }

        public void Restore(IList<StereoLayer> layers)
        {
            layers.Clear();
            foreach (var s in _snapshots)
            {
                layers.Add(s.Copy());
            }
        }
    }

    private readonly LinkedList<Snapshot> _undoStack = new();
    private readonly LinkedList<Snapshot> _redoStack = new();
    private const int MaxHistory = 20;

    public int UndoSize => _undoStack.Count;
    public int RedoSize => _redoStack.Count;
    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;

    public void Clear()
    {
        _undoStack.Clear();
        _redoStack.Clear();
    }

    public void PushState(IList<StereoLayer> layers)
    {
        if (_undoStack.First is not null && _undoStack.First.Value.Matches(layers))
        {
            return;
        }

        _undoStack.AddFirst(new Snapshot(layers));
        if (_undoStack.Count > MaxHistory)
        {
            _undoStack.RemoveLast();
        }
        _redoStack.Clear();
    }

    public void Undo(IList<StereoLayer> layers, Action? onRestored)
    {
        if (!CanUndo) return;

        _redoStack.AddFirst(new Snapshot(layers));
        if (_redoStack.Count > MaxHistory)
        {
            _redoStack.RemoveLast();
        }

        var snapshot = _undoStack.First!.Value;
        _undoStack.RemoveFirst();
        snapshot.Restore(layers);
        onRestored?.Invoke();
    }

    public void Redo(IList<StereoLayer> layers, Action? onRestored)
    {
        if (!CanRedo) return;

        _undoStack.AddFirst(new Snapshot(layers));
        if (_undoStack.Count > MaxHistory)
        {
            _undoStack.RemoveLast();
        }

        var snapshot = _redoStack.First!.Value;
        _redoStack.RemoveFirst();
        snapshot.Restore(layers);
        onRestored?.Invoke();
    }
}
