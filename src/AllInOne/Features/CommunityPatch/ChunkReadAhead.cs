using System;
using System.IO;
using System.Threading.Tasks;

namespace AllInOne.CommunityPatch;

// Only the worker or the caller can own the underlying stream at a time.
// BinaryReader consumes the current block while the next block is being read.
internal sealed class ChunkReadAhead : Stream
{
	internal const int Block = 512 * 1024;
	private readonly BinaryReader reader;
	private readonly Stream input;
	private readonly long length;
	private readonly Func<int> readNext;
	private byte[] current, spare;
	private int offset, available;
	private long position;
	private Task<int> pending;
	private bool serial, closed;

	internal ChunkReadAhead(BinaryReader reader, byte[] first, byte[] second)
	{
		this.reader = reader;
		input = reader.BaseStream;
		length = input.Length;
		position = input.Position;
		current = first;
		spare = second;
		readNext = ReadNext;
	}

	public override long Length => length;
	public override long Position { get => position; set => Seek(value, SeekOrigin.Begin); }
	public override bool CanRead => !closed;
	public override bool CanSeek => !closed;
	public override bool CanWrite => false;
	public override void Flush() { }
	public override void SetLength(long value) => throw new NotSupportedException();
	public override void Write(byte[] buffer, int start, int count) => throw new NotSupportedException();

	private int Join()
	{
		var task = pending;
		pending = null;
		return task.GetAwaiter().GetResult();
	}

	private void Drain()
	{
		if (pending == null) return;
		// A speculative read beyond what the consumer requested cannot invalidate
		// an otherwise successful load. A requested block is retried in Fill.
		try { Join(); }
		catch (Exception) { serial = true; }
	}

	public override long Seek(long value, SeekOrigin origin)
	{
		if (closed) throw new ObjectDisposedException(nameof(ChunkReadAhead));
		Drain();
		if (origin == SeekOrigin.Current)
		{
			value = checked(position + value);
			origin = SeekOrigin.Begin;
		}
		position = input.Seek(value, origin);
		offset = available = 0;
		return position;
	}

	// The consumer only swaps buffers after Join completes.
	private int ReadNext() => input.Read(spare, 0, spare.Length);

	private void Fill()
	{
		offset = 0;
		if (pending == null) available = input.Read(current, 0, current.Length);
		else
		{
			try
			{
				available = Join();
				(current, spare) = (spare, current);
			}
			catch (Exception)
			{
				serial = true;
				input.Position = position;
				available = input.Read(current, 0, current.Length);
			}
		}
		if (serial || available == 0 || position + available >= length) return;
		try { pending = Task.Run(readNext); }
		catch (Exception) { serial = true; }
	}

	public override int Read(byte[] buffer, int start, int count)
	{
		if (closed) throw new ObjectDisposedException(nameof(ChunkReadAhead));
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		if (start < 0 || count < 0 || start > buffer.Length - count) throw new ArgumentOutOfRangeException();
		if (count == 0) return 0;
		if (offset == available) Fill();
		int size = Math.Min(count, available - offset);
		Buffer.BlockCopy(current, offset, buffer, start, size);
		offset += size;
		position += size;
		return size;
	}

	protected override void Dispose(bool disposing)
	{
		if (!closed && disposing)
		{
			closed = true;
			Drain();
			reader.Dispose();
		}
		base.Dispose(disposing);
	}
}
