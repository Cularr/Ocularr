import { useMemo } from 'react';
import Column from 'Components/Table/Column';
import { Order } from 'Series/Series';

const COLUMN_WIDTHS: Record<string, number> = {
  monitored: 42,
  number: 65,
  releaseDateUtc: 180,
  languages: 100,
  pageCount: 100,
  readingDirection: 100,
  size: 100,
  status: 100,
  image: 165,
  releaseGroup: 120,
  customFormatScore: 55,
  indexerFlags: 50,
  actions: 70,
};

const SEQUENTIAL_NUMBER_WIDTH = 95;
const FIXED_COLUMNS = ['monitored', 'number', 'actions'];

function getColumnTrack(name: string, ordering: Order, hasTitle: boolean) {
  if (name === 'title') {
    return '[title] minmax(min-content, 1fr)';
  }

  const width =
    name === 'number' && ordering === 'sequential'
      ? SEQUENTIAL_NUMBER_WIDTH
      : COLUMN_WIDTHS[name];

  if (!width) {
    return 'max-content';
  }

  return !hasTitle && !FIXED_COLUMNS.includes(name)
    ? `minmax(min-content, ${width}fr)`
    : `minmax(min-content, ${width}px)`;
}

function useWorkTableLayout(ordering: Order, columns: Column[]) {
  return useMemo(() => {
    const visibleColumns = columns.filter(({ isVisible }) => isVisible);
    const hasTitle = visibleColumns.some(({ name }) => name === 'title');

    return visibleColumns
      .map(({ name }) => getColumnTrack(name, ordering, hasTitle))
      .join(' ');
  }, [columns, ordering]);
}

export default useWorkTableLayout;
