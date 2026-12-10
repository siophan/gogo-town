using System.Collections.Generic;

namespace Animancer;

public class LazyStack<T> where T : new()
{
	private readonly List<T> Stack;

	private int _CurrentIndex = -1;

	public T Current { get; private set; }

	public LazyStack()
	{
		Stack = new List<T>();
	}

	public LazyStack(int capacity)
	{
		Stack = new List<T>(capacity);
		for (int i = 0; i < capacity; i++)
		{
			// approx: native calls a three argument List<T> method (list, i, new T()) through the generic context here;
			// it is not Add or the indexer getter (those have their own slots), read as the indexer setter.
			Stack[i] = new T();
		}
	}

	public T Increment()
	{
		_CurrentIndex++;
		if (_CurrentIndex == Stack.Count)
		{
			Current = new T();
			Stack.Add(Current);
		}
		else
		{
			Current = Stack[_CurrentIndex];
		}
		return Current;
	}

	public void Decrement()
	{
		_CurrentIndex--;
		if (_CurrentIndex >= 0)
		{
			Current = Stack[_CurrentIndex];
		}
		else
		{
			Current = default(T);
		}
	}
}
