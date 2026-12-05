"""Bounded API transport with an operator-provided endpoint and no redirects."""
import json
import urllib.error
import urllib.request
from urllib.parse import urlsplit

MAX_RESPONSE = 65536


class ModelFailure(RuntimeError):
    pass


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


class Ollama:
    def __init__(self, base_url, model, seed, timeout):
        uri = urlsplit(base_url)
        if (uri.scheme not in {"http", "https"} or not uri.hostname or uri.username is not None
                or uri.path not in {"", "/"} or uri.query or uri.fragment):
            raise ValueError("Нужен доверенный базовый URL Ollama без credentials")
        self.url = base_url.rstrip("/") + "/api/chat"
        self.model, self.seed, self.timeout = model, seed, timeout
        self.opener = urllib.request.build_opener(urllib.request.ProxyHandler({}), NoRedirect())

    def chat(self, messages, schema):
        payload = {"model": self.model, "messages": messages, "format": schema,
                   "stream": False, "think": False,
                   "options": {"temperature": 0, "seed": self.seed, "num_predict": 512,
                               "num_ctx": 8192}}
        request = urllib.request.Request(self.url, json.dumps(payload).encode(),
                                         {"Content-Type": "application/json"})
        try:
            with self.opener.open(request, timeout=self.timeout) as response:
                raw = response.read(MAX_RESPONSE + 1)
        except urllib.error.HTTPError as error:
            raise ModelFailure(f"ollama_http_{error.code}") from None
        except (OSError, urllib.error.URLError) as error:
            raise ModelFailure(f"ollama_transport_{type(error).__name__}") from None
        if len(raw) > MAX_RESPONSE:
            raise ModelFailure("ollama_response_cap")
        try:
            envelope = json.loads(raw)
            if not envelope.get("done") or not isinstance(envelope["message"]["content"], str):
                raise ValueError
            response = {"content": envelope["message"]["content"].encode(
                "utf-8", errors="backslashreplace").decode()}
            for key in ("total_duration", "eval_count", "prompt_eval_count"):
                if type(envelope.get(key)) is int and envelope[key] >= 0:
                    response[key] = envelope[key]
            for key in ("model", "done_reason"):
                if isinstance(envelope.get(key), str):
                    response[key] = envelope[key].encode("utf-8", errors="backslashreplace").decode()
            return response
        except (AttributeError, KeyError, ValueError, TypeError):
            raise ModelFailure("ollama_envelope") from None
