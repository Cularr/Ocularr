import React, { useMemo, useRef, useState } from 'react';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { scrollDirections } from 'Helpers/Props';
import InteractiveSearch from 'InteractiveSearch/InteractiveSearch';
import InteractiveSearchFilters from 'InteractiveSearch/InteractiveSearchFilters';
import { useClearReleasesOnUnmount } from 'InteractiveSearch/useReleases';
import { useSingleSeries } from 'Series/useSeries';
import translate from 'Utilities/String/translate';
import useVolumeTitle from 'Volume/useVolumeTitle';
import { WorkKind } from 'Work/Work';
import { getWorkTerm } from 'Work/workTerms';
import styles from './VolumeInteractiveSearchModalContent.module.css';

export interface VolumeInteractiveSearchModalContentProps {
  chapterCount: number;
  seriesId: number;
  volumeWorkId?: number;
  volumeNumber?: number;
  workKind: WorkKind;
  onModalClose(): void;
}

function VolumeInteractiveSearchModalContent({
  chapterCount,
  seriesId,
  volumeWorkId,
  volumeNumber,
  workKind,
  onModalClose,
}: VolumeInteractiveSearchModalContentProps) {
  useClearReleasesOnUnmount({ seriesId, volumeWorkId, volumeNumber });
  const volumeTitle = useVolumeTitle(seriesId, volumeWorkId, volumeNumber);
  const { chapterTerm } = useSingleSeries(seriesId)!;
  const kind = getWorkTerm(workKind, chapterTerm).pluralLowercase();
  const modalBodyRef = useRef<HTMLDivElement>(null);
  const [filter, setFilter] = useState('');

  const searchPayload = useMemo(
    () => ({ seriesId, volumeWorkId, volumeNumber }),
    [seriesId, volumeWorkId, volumeNumber]
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('InteractiveSearchModalHeaderVolume', {
          volume: volumeTitle,
        })}
      </ModalHeader>

      <ModalBody ref={modalBodyRef} scrollDirection={scrollDirections.BOTH}>
        <div className={styles.filterRow}>
          <InteractiveSearchFilters
            searchPayload={searchPayload}
            filter={filter}
            onFilterChange={setFilter}
          />
        </div>

        <InteractiveSearch
          searchPayload={searchPayload}
          scrollerRef={modalBodyRef}
          filter={filter}
        />
      </ModalBody>

      <ModalFooter className={styles.modalFooter}>
        <div>
          {translate('ChaptersInVolume', {
            chapterCount,
            kind,
            volume: volumeTitle,
          })}
        </div>

        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default VolumeInteractiveSearchModalContent;
