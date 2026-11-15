import React from 'react';
import { CommandBody } from 'Commands/Command';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { useMultipleSeries } from 'Series/useSeries';
import sortByProp from 'Utilities/Array/sortByProp';
import translate from 'Utilities/String/translate';
import formatVolume from 'Volume/formatVolume';
import getVolumeTitle from 'Volume/getVolumeTitle';
import styles from './QueuedTaskRowNameCell.module.css';

function formatTitles(titles: string[]) {
  if (!titles) {
    return null;
  }

  if (titles.length > 11) {
    return (
      <span title={titles.join(', ')}>
        {titles.slice(0, 10).join(', ')}, {titles.length - 10} more
      </span>
    );
  }

  return <span>{titles.join(', ')}</span>;
}

export interface QueuedTaskRowNameCellProps {
  commandName: string;
  body: CommandBody;
  clientUserAgent?: string;
}

export default function QueuedTaskRowNameCell(
  props: QueuedTaskRowNameCellProps
) {
  const { commandName, body, clientUserAgent } = props;
  const seriesIds = 'seriesIds' in body ? [...body.seriesIds] : [];

  if ('seriesId' in body && body.seriesId) {
    seriesIds.push(body.seriesId);
  }

  const series = useMultipleSeries(seriesIds);
  const sortedSeries = series.sort(sortByProp('sortTitle'));
  const volume =
    'volumeWorkId' in body
      ? series
          .find(({ id }) => id === body.seriesId)
          ?.volumes.find(({ workId }) => workId === body.volumeWorkId)
      : undefined;

  return (
    <TableRowCell>
      <span className={styles.commandName}>
        {commandName}
        {sortedSeries.length ? (
          <span> - {formatTitles(sortedSeries.map((s) => s.title))}</span>
        ) : null}
        {volume ? <span> {getVolumeTitle(volume)}</span> : null}
        {!volume && 'volumeNumber' in body && body.volumeNumber ? (
          <span> {formatVolume(body.volumeNumber)}</span>
        ) : null}
      </span>

      {clientUserAgent ? (
        <span
          className={styles.userAgent}
          title={translate('TaskUserAgentTooltip')}
        >
          {translate('From')}: {clientUserAgent}
        </span>
      ) : null}
    </TableRowCell>
  );
}
