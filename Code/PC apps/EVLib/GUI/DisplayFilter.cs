using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

namespace EVLibs.GUI
{
    public class DisplayFilter : IDisposable
    {
        private System.Windows.Forms.Timer _timer;
        private List<Entry> _entries = new List<Entry>();
        private Control _control;
        private float _threshold = 0.2F;

        public DisplayFilter(int interval, Control invoker)
        {
            _control = invoker;
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = interval;
            _timer.Tick += timerTick;
            _timer.Enabled = true;
        }

        ~DisplayFilter() { Dispose(); }

        public void Dispose()
        {
            if (_timer != null)
            {
                _timer.Enabled = false;
                _timer.Tick -= timerTick;
                _timer.Dispose();
                _timer = null;
            }
        }

        public float Threshold
        {
            get { return _threshold; }
            set { _threshold = value; }
        }

        public Entry NewEntry(SetFloatCaller caller)
        {
            Entry e = new Entry(caller, _threshold);
            _entries.Add(e);
            return e;
        }

        public int Interval
        {
            set { _timer.Interval = value; }
            get { return _timer.Interval; }
        }

        private void timerTick(object sender, EventArgs e)
        {
            /*Parallel.For(0, _entries.Count, i =>
            {
                _entries[i].Tick();
            });*/
            Parallel.ForEach<Entry>(_entries, entry => 
            {
                entry.Tick();
            });
            /*foreach (Entry entry in _entries)
            {
                entry.Tick();
            }*/
        }

        public delegate void SetFloatCaller(double val);

        public class Entry
        {
            public float Gain = 0, In = 0;
            private float _state = 0, _threshold;
            private SetFloatCaller _caller;
            internal Entry(SetFloatCaller caller, float threshold)
            {
                if (caller == null)
                    throw new Exception("Can't be null");
                _caller = caller;
                _threshold = threshold;
            }

            internal void Tick()
            {
                float diff = In - _state;
                if (diff == 0F)
                    return;
                if (Math.Abs(diff) > _threshold)
                {
                    _state += diff * Gain;
                }
                else
                    _state = In;
                _caller(_state);
            }
        }

    }
}
