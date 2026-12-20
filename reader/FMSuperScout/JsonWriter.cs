using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace FMSuperScout;

public sealed class JsonWriter : IDisposable
{
	private readonly StreamWriter _w;

	private readonly StringBuilder _sb = new StringBuilder(65536);

	private bool _needComma;

	private bool _closed;

	public JsonWriter(string path)
	{
		_w = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), 1048576);
	}

	private void Sep()
	{
		if (_needComma)
		{
			_sb.Append(',');
		}
		_needComma = false;
		if (_sb.Length > 32768)
		{
			_w.Write(_sb);
			_sb.Clear();
		}
	}

	public void BeginObj()
	{
		Sep();
		_sb.Append('{');
	}

	public void EndObj()
	{
		_sb.Append('}');
		_needComma = true;
	}

	public void BeginArr()
	{
		Sep();
		_sb.Append('[');
	}

	public void EndArr()
	{
		_sb.Append(']');
		_needComma = true;
	}

	public void Key(string name)
	{
		Sep();
		_sb.Append('"').Append(name).Append("\":");
	}

	public void Val(string s)
	{
		Sep();
		if (s == null)
		{
			_sb.Append("null");
		}
		else
		{
			_sb.Append('"');
			foreach (char c in s)
			{
				switch (c)
				{
				case '"':
					_sb.Append("\\\"");
					continue;
				case '\\':
					_sb.Append("\\\\");
					continue;
				case '\n':
					_sb.Append("\\n");
					continue;
				case '\r':
					_sb.Append("\\r");
					continue;
				case '\t':
					_sb.Append("\\t");
					continue;
				}
				if (c < ' ')
				{
					StringBuilder stringBuilder = _sb.Append("\\u");
					int num = c;
					stringBuilder.Append(num.ToString("x4"));
				}
				else
				{
					_sb.Append(c);
				}
			}
			_sb.Append('"');
		}
		_needComma = true;
	}

	public void Val(long v)
	{
		Sep();
		_sb.Append(v.ToString(CultureInfo.InvariantCulture));
		_needComma = true;
	}

	public void Val(double v)
	{
		Sep();
		_sb.Append(double.IsFinite(v) ? v.ToString("R", CultureInfo.InvariantCulture) : "null");
		_needComma = true;
	}

	public void Val(bool v)
	{
		Sep();
		_sb.Append(v ? "true" : "false");
		_needComma = true;
	}

	public void Null()
	{
		Sep();
		_sb.Append("null");
		_needComma = true;
	}

	public void Prop(string k, string v)
	{
		Key(k);
		Val(v);
	}

	public void Prop(string k, long v)
	{
		Key(k);
		Val(v);
	}

	public void Prop(string k, bool v)
	{
		Key(k);
		Val(v);
	}

	public void Null4(string k)
	{
		Key(k);
		Null();
	}

	public void PropOpt(string k, long? v)
	{
		if (v.HasValue)
		{
			Key(k);
			Val(v.Value);
		}
	}

	public void Close()
	{
		if (!_closed)
		{
			_closed = true;
			_w.Write(_sb);
			_sb.Clear();
			_w.Flush();
			_w.Dispose();
		}
	}

	public void Dispose()
	{
		if (_closed)
		{
			return;
		}
		_closed = true;
		try
		{
			_w.Dispose();
		}
		catch
		{
		}
	}
}
