# Ceyo Vehicle Physics — Parameter Notes

This document describes the original Ceyo tuning fields and how the Unity solver uses them. Values are game-tuning controls, not guaranteed real-world measurements.

## Aerodynamics

- `aerodynamicResistance`: produces an opposing force that grows with vehicle speed. The scale is a gameplay tuning value, not a wind-tunnel drag coefficient.
- `downforceStrength`: adds a speed-dependent downward load to improve high-speed stability.

## Drivetrain

- `frontDriveShare`: distributes drive force between front and rear axles. 0 means rear-drive, 0.5 balanced all-wheel drive, and 1 front-drive.
- `enginePower`: scales the engine force request.
- `gearCount`, `topSpeedKph`, `engineResponse`, `upshiftResponse`, `downshiftResponse`: control the simplified automatic transmission response.
- `drivetrainEfficiency`, `finalDriveRatio`, `engineRedlineRPM`, `engineIdleRPM`: control drivetrain losses, gearing and engine speed range.

## Braking and steering

- `brakeStrength`: service-brake torque request. Actual deceleration is limited by tyre contact forces.
- `frontBrakeShare`: proportion of service braking assigned to the front axle.
- `handbrakeStrength`: additional rear-wheel brake torque.
- `maximumSteeringAngle`: maximum front wheel steering angle in degrees. Speed fade and optional Ackermann correction are applied by the controller.

## Tyres and grip

- `peakGrip`: peak tyre acceleration capability, scaled by normal load.
- `slidingGrip`: tyre capability after the peak slip region.
- `lateralGripAngle`: lateral slip response tuning angle.
- `frontGripShare`: front/rear grip balance around a neutral 0.5 value.
- `surfaceGripLoss`: scales the grip reduction applied by rough or low-grip surfaces.
- `longitudinalPeakSlip`, `lowSpeedSlipReference`, `wheelRotationalInertia`: shape longitudinal slip and wheel spin response.

## Suspension and mass

- `springStrength`: spring stiffness scale. Static ride height is controlled by `targetStaticCompression`.
- `compressionDamping` and `reboundDamping`: damping multipliers for suspension compression and extension.
- `suspensionTravel`: available suspension movement.
- `antiRollStrength`: resists left/right suspension compression differences on an axle.
- `vehicleMass`, `centerOfMassOffset`, `inertiaScale`: set body mass distribution and rotational response.

## Solver notes

Each wheel casts a ray to find the ground, estimates suspension compression and normal load, then computes longitudinal and lateral tyre forces. The combined tyre force is limited by available grip. Anti-roll forces are calculated per axle. This is a custom gameplay-oriented model; the parameters are not a claim of exact physical equivalence to another simulation.
