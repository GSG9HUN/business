import base64
import hashlib
import hmac
import json
import time
import uuid


def encode(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=")


def token(actor_guild, key, issuer="playback", actor="42"):
    now = int(time.time())
    claims = dict(iss=issuer, aud="playlists", actor_id=actor, guild_id=actor_guild,
                  iat=now, nbf=now, exp=now + 60, jti=uuid.uuid4().hex)
    if actor_guild is None:
        del claims["actor_id"], claims["guild_id"]
        claims["sub"] = actor
    body = encode(b'{"alg":"HS256","typ":"JWT"}') + b"." + encode(json.dumps(claims).encode())
    return (body + b"." + encode(hmac.new(key, body, hashlib.sha256).digest())).decode()
