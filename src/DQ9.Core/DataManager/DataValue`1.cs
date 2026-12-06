// Decompiled with JetBrains decompiler
// Type: DQ9_Cheat.DataManager.DataValue`1
// Assembly: DQ9_Cheat, Version=0.7.0.57, Culture=neutral, PublicKeyToken=null
// MVID: 9E5BE672-CBE6-45FB-AC35-96531044560E
// Assembly location: dq9_save_editor_0.7\DQCheat.Patched.0.7.exe

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace DQ9_Cheat.DataManager;

internal class DataValue<T> : DataValueBase where T : IComparable, IConvertible, IComparable<T>, IEquatable<T>
{
    private readonly Stack<T> _redoValueList = new();
    private readonly Stack<T> _undoValueList = new();

    public DataValue(SaveData owner, uint offset, T min, T max)
    {
        _dataOffset = offset;
        Min = min;
        Max = max;
        _owner = owner;
    }

    public T Min { get; }

    public T Max { get; }

    // PERF: every engine read used to go through Marshal.PtrToStructure
    // (reflection marshalling of the raw byte buffer) and every write through
    // Marshal.StructureToPtr; on WebAssembly each such call is costly. The
    // engine only ever instantiates primitive types (byte, ushort, uint, int,
    // ulong) whose in-memory layout is exactly the save-file layout, so the
    // direct Unsafe.Read/Unsafe.Write below is behaviour-identical and also
    // fixes the theoretical bool case: a managed bool is 1 byte here, like in
    // the save, instead of the 4-byte Win32 BOOL the marshaler produced.
    private unsafe T InnerValue
    {
        set
        {
            if (value.CompareTo(Min) < 0 || value.CompareTo(Max) > 0 || value.CompareTo(Value) == 0)
                return;
            fixed (byte* dataPtr = &_owner.Data[(int)_dataOffset])
                Unsafe.Write(dataPtr, value);
        }
    }

    public unsafe T Value
    {
        get
        {
            T obj;
            fixed (byte* dataPtr = &_owner.Data[(int)_dataOffset])
                obj = Unsafe.Read<T>(dataPtr);

            if (obj.CompareTo(Min) < 0)
                obj = Min;
            if (obj.CompareTo(Max) > 0)
                obj = Max;
            return obj;
        }
        set
        {
            if (value.CompareTo(Min) < 0 || value.CompareTo(Max) > 0 || value.CompareTo(Value) == 0)
                return;
            if (_redoValueList.Count > 0)
                _redoValueList.Clear();
            _undoValueList.Push(Value);
            fixed (byte* dataPtr = &_owner.Data[(int)_dataOffset])
                Unsafe.Write(dataPtr, value);
            SaveDataManager.Instance.UndoRedoMgr.Edited(new UndoRedoDataValue(this));
        }
    }

    public override void Undo()
    {
        if (_undoValueList.Count <= 0)
            return;
        var obj = _undoValueList.Pop();
        _redoValueList.Push(Value);
        InnerValue = obj;
    }

    public override void Redo()
    {
        if (_redoValueList.Count <= 0)
            return;
        var obj = _redoValueList.Pop();
        _undoValueList.Push(Value);
        InnerValue = obj;
    }
}
