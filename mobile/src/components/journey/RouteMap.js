import { Fragment } from 'react';
import Svg, { Circle, Polyline, Text as SvgText } from 'react-native-svg';
import { colors } from '../../theme/colors';
import { typography } from '../../theme/typography';

// The backend has no per-segment minutes, so we only draw the places.
const MAX_PER_ROW = 4;
const NODE_RADIUS = 12;
const ROW_HEIGHT = 76;
const TOP_PAD = 26;
const SIDE_PAD = 26;

function chunk(items, size) {
  const rows = [];
  for (let i = 0; i < items.length; i += size) {
    rows.push(items.slice(i, i + size));
  }
  return rows;
}

/**
 * Draws the route places as nodes joined by one line.
 * Up to 4 places sit in a row; longer routes wrap to a second row.
 * Props: route (string[]), currentIndex (number, optional), width (number).
 */
export function RouteMap({ route = [], currentIndex = -1, width = 320 }) {
  if (!Array.isArray(route) || route.length === 0) return null;

  const rows = chunk(route, MAX_PER_ROW);
  const height = rows.length * ROW_HEIGHT + TOP_PAD;
  const positions = [];

  rows.forEach((row, rowIndex) => {
    const y = TOP_PAD + rowIndex * ROW_HEIGHT;
    row.forEach((place, colIndex) => {
      const x =
        row.length === 1
          ? width / 2
          : SIDE_PAD + (colIndex * (width - 2 * SIDE_PAD)) / (row.length - 1);

      positions.push({ place, x, y, index: positions.length });
    });
  });

  const lastIndex = route.length - 1;
  const points = positions.map((node) => `${node.x},${node.y}`).join(' ');

  return (
    <Svg width="100%" height={height} viewBox={`0 0 ${width} ${height}`}>
      {positions.length > 1 ? (
        <Polyline points={points} fill="none" stroke={colors.border} strokeWidth={2} />
      ) : null}

      {positions.map((node) => {
        const isStart = node.index === 0;
        const isDestination = node.index === lastIndex;
        const isCurrent = node.index === currentIndex;
        const emphasised = isStart || isDestination || isCurrent;

        return (
          <Fragment key={`${node.index}-${node.place}`}>
            <Circle
              cx={node.x}
              cy={node.y}
              r={NODE_RADIUS}
              fill={colors.background}
              stroke={isStart || isDestination ? colors.primary : colors.border}
              strokeWidth={isCurrent ? 4 : 2}
            />
            {emphasised ? (
              <Circle
                cx={node.x}
                cy={node.y}
                r={4}
                fill={isCurrent ? colors.success : colors.primary}
              />
            ) : null}
            <SvgText
              x={node.x}
              y={node.y + NODE_RADIUS + 16}
              fontSize={typography.sizes.xs}
              fill={emphasised ? colors.text : colors.textMuted}
              textAnchor="middle"
            >
              {node.place}
            </SvgText>
          </Fragment>
        );
      })}
    </Svg>
  );
}
