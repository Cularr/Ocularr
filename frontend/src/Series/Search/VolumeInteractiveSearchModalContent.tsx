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
import translate from 'Utilities/String/translate';
import formatVolume from 'Volume/formatVolume';
import styles from './VolumeInteractiveSearchModalContent.module.css';

export interface VolumeInteractiveSearchModalContentProps {
  chapterCount: number;
  seriesId: number;
  volumeNumber: number;
  onModalClose(): void;
}

function VolumeInteractiveSearchModalContent({
  chapterCount,
  seriesId,
  volumeNumber,
  onModalClose,
}: VolumeInteractiveSearchModalContentProps) {
  useClearReleasesOnUnmount({ seriesId, volumeNumber });
  const modalBodyRef = useRef<HTMLDivElement>(null);
  const [filter, setFilter] = useState('');

  const searchPayload = useMemo(
    () => ({ seriesId, volumeNumber }),
    [seriesId, volumeNumber]
  );

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {volumeNumber === null
          ? translate('InteractiveSearchModalHeader')
          : translate('InteractiveSearchModalHeaderSeason', {
              volume: formatVolume(volumeNumber) as string,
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
          {translate('EpisodesInSeason', {
            chapterCount,
          })}
        </div>

        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default VolumeInteractiveSearchModalContent;
