# Third-party notices

## RocketSim

The aerial rotation model (`Assets/Scripts/Car/AerialModel.cs`) and the car handling
constants (`Assets/Scripts/Car/CarTuning.cs`) are ported from RocketSim
(https://github.com/ZealanL/RocketSim): `src/Sim/Car/Car.cpp` (`_UpdateAirTorque`,
`_FinishPhysicsTick`) and `src/RLConst.h`.

```
MIT License

Copyright (c) 2022 ZealanL

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## DAR trainer

The controller behaviour (per-stick deadzone and sensitivity, hold-only directional and free
air roll, Xbox / PlayStation presets, remappable buttons) follows the DAR air-roll trainer,
which builds on L4 DAR Prototype by KronosDevoured. No code or assets were copied from it
apart from the RocketSim port above; its car models are not used.
