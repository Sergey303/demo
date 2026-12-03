"""Live protocol smoke. Queries only a public, established brand."""
import asyncio
import json
import sys
from pathlib import Path
from mcp import Client, StdioServerParameters

async def main():
    params = StdioServerParameters(command=sys.executable, args=[str(Path(__file__).with_name("server.py"))])
    async with Client(params, read_timeout_seconds=120) as client:
        catalog = await client.list_tools()
        assert [t.name for t in catalog.tools] == ["check_brand"]
        output = await client.call_tool("check_brand", {"name":"Яндекс","domains":["yandex.ru"],"classes":[42]})
        assert not output.is_error, output
        data = output.structured_content
        if data is None:
            assert len(output.content) == 1 and output.content[0].type == 'text'
            data = json.loads(output.content[0].text)
        assert data["verdict"] == "not_cleared"
        assert any(r["check"]=="dns" and r["status"]=="found" for r in data["checks"])
        assert any(r["check"]=="rospatent" and r["status"]=="found" and r["total"]>0 for r in data["checks"]), data
        assert any(r["check"]=="linkmark" and r["status"]=="found" and r["total"]>0 for r in data["checks"]), data
        print("MCP tools/list and tools/call passed")
        print([(r["check"],r["status"]) for r in data["checks"]])

if __name__ == "__main__":
    asyncio.run(main())
