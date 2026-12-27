using System;
using System.IO.Ports;

namespace EvseManager
{
    public class ModbusRtu : IDisposable
    {
        private readonly SerialPort _port;

        public ModbusRtu(string portName, int baudRate = 9600)
        {
            _port = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One)
            {
                ReadTimeout = 1000,
                WriteTimeout = 1000
            };
            _port.Open();
        }

        public ushort[] ReadHoldingRegisters(byte slaveId, ushort startAddr, ushort count)
        {
            byte[] req = new byte[8];
            req[0] = slaveId;
            req[1] = 0x03; // Function Code: Read Holding Registers
            req[2] = (byte)(startAddr >> 8);
            req[3] = (byte)(startAddr & 0xFF);
            req[4] = (byte)(count >> 8);
            req[5] = (byte)(count & 0xFF);

            ushort crc = ComputeCrc(req, 6);
            req[6] = (byte)(crc & 0xFF);
            req[7] = (byte)(crc >> 8);

            _port.DiscardInBuffer();
            _port.Write(req, 0, req.Length);

            int expectedBytes = 5 + count * 2;
            byte[] resp = ReadExact(expectedBytes);

            if (resp[0] != slaveId || resp[1] != 0x03)
                throw new Exception($"Unerwartete Antwort (Code 0x{resp[1]:X2})");

            ushort[] result = new ushort[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = (ushort)((resp[3 + i * 2] << 8) | resp[4 + i * 2]);
            }
            return result;
        }

        public void WriteSingleRegister(byte slaveId, ushort regAddr, ushort value)
        {
            // EVSE-WB nutzt Function Code 0x10 (Write Multiple Registers) auch für 1 Register
            byte[] req = new byte[11];
            req[0] = slaveId;
            req[1] = 0x10; // Function Code: Write Multiple Registers
            req[2] = (byte)(regAddr >> 8);
            req[3] = (byte)(regAddr & 0xFF);
            req[4] = 0x00; // Anzahl Register High-Byte (1)
            req[5] = 0x01; // Anzahl Register Low-Byte (1)
            req[6] = 0x02; // Byte-Anzahl der Nutzdaten (2 Bytes)
            req[7] = (byte)(value >> 8);
            req[8] = (byte)(value & 0xFF);

            ushort crc = ComputeCrc(req, 9);
            req[9] = (byte)(crc & 0xFF);
            req[10] = (byte)(crc >> 8);

            _port.DiscardInBuffer();
            _port.Write(req, 0, req.Length);

            byte[] resp = ReadExact(8);
            if (resp[0] != slaveId || resp[1] != 0x10)
                throw new Exception($"Schreibfehler (Antwort 0x{resp[1]:X2})");
        }

        private byte[] ReadExact(int count)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = _port.Read(buffer, offset, count - offset);
                if (read == 0)
                    throw new TimeoutException("Keine vollständige Antwort von der EVSE.");
                offset += read;
            }
            return buffer;
        }

        private static ushort ComputeCrc(byte[] data, int length)
        {
            ushort crc = 0xFFFF;
            for (int pos = 0; pos < length; pos++)
            {
                crc ^= data[pos];
                for (int i = 8; i != 0; i--)
                {
                    if ((crc & 0x0001) != 0)
                    {
                        crc >>= 1;
                        crc ^= 0xA001;
                    }
                    else
                    {
                        crc >>= 1;
                    }
                }
            }
            return crc;
        }

            public void Dispose()
     {
         if (_port.IsOpen)
         {
             _port.Close();
             System.Threading.Thread.Sleep(50);
         }
         _port.Dispose();
     }
}
}