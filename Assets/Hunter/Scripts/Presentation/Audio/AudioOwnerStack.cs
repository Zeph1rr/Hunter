using System.Collections.Generic;

namespace Hunter.Presentation.Audio
{
    /// <summary>
    /// Владельцы зацикленного трека (музыки или эмбиента): сцена или оверлей просит трек,
    /// пока жив. Побеждает последний запрос, поэтому соседние сцены и загрузочный экран
    /// передают друг другу один и тот же трек без остановки и перезапуска.
    /// </summary>
    public sealed class AudioOwnerStack
    {
        /// <summary>Общий владелец для запросов без объекта: такие запросы живут до Clear.</summary>
        private static readonly object UnknownOwner = new object();

        private readonly List<Entry> _entries = new List<Entry>();

        /// <summary>Трек, который должен играть сейчас; None — звук не нужен.</summary>
        public AudioClipId Desired => _entries.Count == 0
            ? AudioClipId.None
            : _entries[_entries.Count - 1].Clip;

        /// <summary>Просит трек для владельца; повторный запрос того же владельца заменяет трек.</summary>
        public void Request(object owner, AudioClipId clip)
        {
            var key = owner ?? UnknownOwner;
            var index = IndexOf(key);
            if (index >= 0)
            {
                _entries.RemoveAt(index);
            }

            _entries.Add(new Entry(key, clip));
        }

        /// <summary>Снимает запрос владельца: побеждает предыдущий живой запрос.</summary>
        public bool Release(object owner)
        {
            var index = IndexOf(owner ?? UnknownOwner);
            if (index < 0)
            {
                return false;
            }

            _entries.RemoveAt(index);
            return true;
        }

        /// <summary>Забывает всех владельцев: используется при выходе и перезапуске Play Mode.</summary>
        public void Clear()
        {
            _entries.Clear();
        }

        private int IndexOf(object owner)
        {
            for (var index = 0; index < _entries.Count; index++)
            {
                if (ReferenceEquals(_entries[index].Owner, owner))
                {
                    return index;
                }
            }

            return -1;
        }

        private readonly struct Entry
        {
            public Entry(object owner, AudioClipId clip)
            {
                Owner = owner;
                Clip = clip;
            }

            public object Owner { get; }

            public AudioClipId Clip { get; }
        }
    }
}
