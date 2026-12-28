using UnityEngine;
using GravJump;

var terra = GameObject.Find("Terra");
var orbit = terra.GetComponent<OrbitBody>();
var planetGravity = terra.GetComponent<GravityBody>();
var starPosition = GameObject.Find("Star").transform.position;

Vector2 radial = ((Vector2)terra.transform.position - (Vector2)starPosition).normalized;
Vector2 planetVelocity = Vector2.Perpendicular(radial) * orbit.Speed;

Vector2 offset = new Vector2(0f, 1f) * 8f;
var shipBody = GameObject.Find("Ship").GetComponent<Rigidbody2D>();
shipBody.position = (Vector2)terra.transform.position + offset;
shipBody.linearVelocity = planetVelocity
    + Vector2.Perpendicular(offset.normalized) * GravityBody.CircularSpeed(planetGravity.gravityMass, 8f);

$"placed 8 units from Terra | planetMass={planetGravity.gravityMass} planetSpeed={orbit.Speed:0.00} shipSpeed={shipBody.linearVelocity.magnitude:0.00}";
