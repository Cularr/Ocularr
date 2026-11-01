import React, { useMemo } from 'react';
import useSeriesHistory from 'Activity/History/useSeriesHistory';
import Alert from 'Components/Alert';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { kinds } from 'Helpers/Props';
import seriesHistoryColumns from 'Series/History/seriesHistoryColumns';
import SeriesHistoryRow from 'Series/History/SeriesHistoryRow';
import translate from 'Utilities/String/translate';
import useWorks from 'Work/useWorks';

interface VolumeHistoryProps {
  seriesId: number;
  volumeWorkId: number;
}

function VolumeHistory({ seriesId, volumeWorkId }: VolumeHistoryProps) {
  const { data: works } = useWorks({ seriesId }, { isShared: false });
  const workById = useMemo(
    () => new Map(works.map((work) => [work.id, work])),
    [works]
  );

  const { data, isFetching, isFetched, error } = useSeriesHistory(
    seriesId,
    volumeWorkId
  );

  const hasItems = !!data.length;

  if (isFetching) {
    return <LoadingIndicator />;
  }

  if (!isFetching && !!error) {
    return (
      <Alert kind={kinds.DANGER}>{translate('EpisodeHistoryLoadError')}</Alert>
    );
  }

  if (isFetched && !hasItems && !error) {
    return <Alert kind={kinds.INFO}>{translate('NoEpisodeHistory')}</Alert>;
  }

  if (isFetched && hasItems && !error) {
    return (
      <Table columns={seriesHistoryColumns}>
        <TableBody>
          {data.map((item) => {
            return (
              <SeriesHistoryRow
                key={item.id}
                fullSeries={false}
                {...item}
                work={workById.get(item.workId)}
              />
            );
          })}
        </TableBody>
      </Table>
    );
  }

  return null;
}

export default VolumeHistory;
