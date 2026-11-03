import React from 'react';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import {
  OTHER_PROTOCOL_KINDS,
  useProtocolGroups,
} from 'DownloadClient/useDownloadProtocols';
import { kinds } from 'Helpers/Props';
import { SelectedSchema } from 'Settings/useProviderSchema';
import translate from 'Utilities/String/translate';
import { useIndexerSchema } from '../useIndexers';
import AddIndexerItem from './AddIndexerItem';
import styles from './AddIndexerModalContent.module.css';

export interface AddIndexerModalContentProps {
  onIndexerSelect: (selectedSchema: SelectedSchema) => void;
  onModalClose: () => void;
}

function AddIndexerModalContent({
  onIndexerSelect,
  onModalClose,
}: AddIndexerModalContentProps) {
  const { isSchemaLoading, isSchemaFetched, schemaError, schema } =
    useIndexerSchema();

  const { groups, isProtocolsLoading, isProtocolsFetched, protocolsError } =
    useProtocolGroups(schema);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('AddIndexer')}</ModalHeader>

      <ModalBody>
        {isSchemaLoading || isProtocolsLoading ? <LoadingIndicator /> : null}

        {!isSchemaLoading &&
        !isProtocolsLoading &&
        (!!schemaError || !!protocolsError) ? (
          <Alert kind={kinds.DANGER}>{translate('AddIndexerError')}</Alert>
        ) : null}

        {isSchemaFetched &&
        isProtocolsFetched &&
        !schemaError &&
        !protocolsError ? (
          <div className={styles.indexers}>
            <div className={styles.group}>
              <h3 className={styles.groupHeading}>{translate('Usenet')}</h3>

              {groups.usenet.map((indexer) => (
                <AddIndexerItem
                  key={indexer.implementation}
                  {...indexer}
                  implementation={indexer.implementation}
                  onIndexerSelect={onIndexerSelect}
                />
              ))}
            </div>

            <div className={styles.group}>
              <h3 className={styles.groupHeading}>{translate('Torrents')}</h3>

              {groups.torrent.map((indexer) => (
                <AddIndexerItem
                  key={indexer.implementation}
                  {...indexer}
                  implementation={indexer.implementation}
                  onIndexerSelect={onIndexerSelect}
                />
              ))}
            </div>

            {OTHER_PROTOCOL_KINDS.map(({ kind, label }) =>
              groups[kind].length ? (
                <div key={kind} className={styles.group}>
                  <h3 className={styles.groupHeading}>{translate(label)}</h3>

                  {groups[kind].map((indexer) => (
                    <AddIndexerItem
                      key={indexer.implementation}
                      {...indexer}
                      implementation={indexer.implementation}
                      onIndexerSelect={onIndexerSelect}
                    />
                  ))}
                </div>
              ) : null
            )}
          </div>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Close')}</Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default AddIndexerModalContent;
