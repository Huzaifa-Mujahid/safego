"""Shortest route over the demo road map, used to make synthetic ETAs realistic.

This is a tiny copy of the backend graph. It is only used while generating
data, never at runtime by the mobile app.
"""

from __future__ import annotations

import heapq

import config

# place -> list of (neighbour, minutes)
Graph = dict[str, list[tuple[str, int]]]


def build_graph(roads: list[tuple[str, str, int]] | None = None) -> Graph:
    """Build an undirected adjacency list from the road list."""
    graph: Graph = {place: [] for place in config.PLACES}
    for start, end, minutes in config.ROADS if roads is None else roads:
        graph.setdefault(start, []).append((end, minutes))
        graph.setdefault(end, []).append((start, minutes))
    return graph


def shortest_route(start: str, destination: str) -> tuple[list[str], int]:
    """Return (path, total minutes) for the fastest route using Dijkstra.

    Raises ValueError when a place is unknown or no path exists.
    """
    graph = build_graph()

    if start not in graph:
        raise ValueError(f"Unknown place: {start}")
    if destination not in graph:
        raise ValueError(f"Unknown place: {destination}")
    if start == destination:
        return [start], 0

    # distance table + parent table for rebuilding the path
    best: dict[str, int] = {start: 0}
    parent: dict[str, str] = {}
    queue: list[tuple[int, str]] = [(0, start)]

    while queue:
        minutes, place = heapq.heappop(queue)
        if minutes > best.get(place, float("inf")):
            continue
        if place == destination:
            break
        for neighbour, cost in graph[place]:
            candidate = minutes + cost
            if candidate < best.get(neighbour, float("inf")):
                best[neighbour] = candidate
                parent[neighbour] = place
                heapq.heappush(queue, (candidate, neighbour))

    if destination not in best:
        raise ValueError(f"No route found from {start} to {destination}")

    path = [destination]
    while path[-1] != start:
        path.append(parent[path[-1]])
    path.reverse()

    return path, best[destination]


def all_pairs() -> dict[tuple[str, str], tuple[list[str], int]]:
    """Pre-compute every route once (small map, keeps generation fast)."""
    result: dict[tuple[str, str], tuple[list[str], int]] = {}
    for start in config.PLACES:
        for destination in config.PLACES:
            if start != destination:
                result[(start, destination)] = shortest_route(start, destination)
    return result
