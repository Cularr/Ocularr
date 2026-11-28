import React from 'react';
import useSeriesHistory from 'Activity/History/useSeriesHistory';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import translate from 'Utilities/String/translate';
import useVolumeTitle from 'Volume/useVolumeTitle';
import seriesHistoryColumns from './seriesHistoryColumns';
import SeriesHistoryRow from './SeriesHistoryRow';
import styles from './SeriesHistoryModalContent.module.css';

export interface SeriesHistoryModalContentProps {
  seriesId: number;
  volumeWorkId?: number;
  volumeNumber?: number;
  onModalClose: () => void;
}

function SeriesHistoryModalContent({
  seriesId,
  volumeWorkId,
  volumeNumber,
  onModalClose,
}: SeriesHistoryModalContentProps) {
  const { isFetching, isFetched, error, data } = useSeriesHistory(
    seriesId,
    volumeWorkId,
    volumeNumber
  );
  const volumeTitle = useVolumeTitle(seriesId, volumeWorkId, volumeNumber);

  const fullSeries = volumeWorkId == null && volumeNumber == null;
  const hasItems = !!data.length;

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {fullSeries
          ? translate('History')
          : translate('HistoryModalHeaderVolume', {
              volume: volumeTitle,
            })}
      </ModalHeader>

      <ModalBody>
        {isFetching && !isFetched ? <LoadingIndicator /> : null}

        {!isFetching && !!error ? (
          <p className={styles.error}>{translate('HistoryLoadError')}</p>
        ) : null}

        {isFetched && !hasItems && !error ? (
          <div>{translate('NoHistory')}</div>
        ) : null}

        {isFetched && hasItems && !error ? (
          <Table columns={seriesHistoryColumns}>
            <TableBody>
              {data.map((item) => {
                return (
                  <SeriesHistoryRow
                    key={item.id}
                    fullSeries={fullSeries}
                    {...item}
                  />
                );
              })}
            </TableBody>
          </Table>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default SeriesHistoryModalContent;
